using System.Threading.RateLimiting;
using FunBox.Api.Auth;
using FunBox.Api.Data;
using FunBox.Api.Friends;
using FunBox.Api.Games;
using FunBox.Api.Games.IsimSehir;
using FunBox.Api.Games.Tabu;
using FunBox.Api.Games.KarisikKelimeler;
using FunBox.Api.Games.SonKart;
using FunBox.Api.Games.CizGecir;
using FunBox.Api.Games.BenKimim;
using FunBox.Api.Games.KimDahaMuhtemel;
using FunBox.Api.Games.Tombala;
using FunBox.Api.Profile;
using FunBox.Api.Realtime;
using FunBox.Api.Rooms;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// Render (and similar hosts) tell the app which port to listen on.
if (Environment.GetEnvironmentVariable("PORT") is { Length: > 0 } port)
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// Supabase doesn't use GSS/Kerberos; skipping it avoids probing for libgssapi in the container.
var dbConnection = new NpgsqlConnectionStringBuilder(config.GetConnectionString("Default"))
{
    GssEncryptionMode = GssEncryptionMode.Disable,
}.ConnectionString;
builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(dbConnection));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TokenService>();
builder.Services.AddHttpClient<IAvatarStorage, SupabaseAvatarStorage>();
builder.Services.AddScoped<FriendService>();
builder.Services.AddSingleton<IFriendNotifier, SignalRFriendNotifier>();
builder.Services.AddSingleton<IGameModule, TombalaModule>();
builder.Services.AddSingleton<ITabuCardSource, EfTabuCardSource>();
builder.Services.AddSingleton<IGameModule, TabuModule>();
builder.Services.AddSingleton<IGameModule, IsimSehirModule>();
builder.Services.AddSingleton<IMuhtemelQuestionSource, EfMuhtemelQuestionSource>();
builder.Services.AddSingleton<IGameModule, MuhtemelModule>();
builder.Services.AddSingleton<IKarisikWordSource, EfKarisikWordSource>();
builder.Services.AddSingleton<IGameModule, KarisikModule>();
builder.Services.AddSingleton<IGameModule, SonKartModule>();
builder.Services.AddSingleton<IGameModule, CizGecirModule>();
builder.Services.AddSingleton<IGameModule, BenKimimModule>();
builder.Services.AddSingleton<RoomManager>();
builder.Services.AddSingleton<JoinAttempts>();
builder.Services.AddSingleton<PresenceTracker>();
builder.Services.AddSingleton<IPresenceReader>(sp => sp.GetRequiredService<PresenceTracker>());
builder.Services.AddSingleton<RoomBroadcaster>();
builder.Services.AddSingleton<InviteStore>();
builder.Services.AddSingleton<IRoomEvents, SignalRRoomEvents>();
builder.Services.AddSingleton<IUserIdProvider, SubClaimUserIdProvider>();
// Drawings in Çiz Geçir can be up to 256 KB; the default limit is 32 KB.
builder.Services.AddSignalR(o => o.MaximumReceiveMessageSize = 512 * 1024);
builder.Services.AddHostedService<RoomCleanupService>();
builder.Services.AddHostedService<GameTickService>();

builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    // Render terminates TLS at its proxy and appends the client IP; trust exactly one hop.
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.ForwardLimit = 1;
    o.KnownProxies.Clear();
    o.KnownIPNetworks.Clear();
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        IssuerSigningKey = TokenService.KeyFrom(config),
        NameClaimType = "name",
    };
    o.Events = new JwtBearerEvents
    {
        OnMessageReceived = ctx =>
        {
            var token = ctx.Request.Query["access_token"];
            if (!string.IsNullOrEmpty(token) && ctx.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                ctx.Token = token;
            return Task.CompletedTask;
        },
    };
});
// Token ömrü uygulamanın saatiyle doğrulanır (token da o saatle imzalanıyor).
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<TimeProvider>((o, time) => o.TokenValidationParameters.LifetimeValidator = (notBefore, expires, _, p) =>
    {
        var now = time.GetUtcNow().UtcDateTime;
        return (notBefore is null || notBefore <= now + p.ClockSkew) && (expires is null || expires > now - p.ClockSkew);
    });
builder.Services.AddAuthorization();

var corsOrigins = (config["Cors:Origins"] ?? "")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

var authPerMinute = config.GetValue("RateLimit:AuthPerMinute", 10);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("auth", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = authPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    // Avatar uploads per signed-in user (each one is a file in storage).
    var avatarPerMinute = config.GetValue("RateLimit:AvatarPerMinute", 10);
    o.AddPolicy("avatar", http => RateLimitPartition.GetFixedWindowLimiter(
        http.User.FindFirst("sub")?.Value ?? http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = avatarPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    // Room creation per signed-in user (each room lives in memory until swept).
    var roomsPerMinute = config.GetValue("RateLimit:RoomsPerMinute", 20);
    o.AddPolicy("rooms", http => RateLimitPartition.GetFixedWindowLimiter(
        http.User.FindFirst("sub")?.Value ?? http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = roomsPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    // The register form checks availability while typing; keep that off the login/register budget.
    o.AddPolicy("availability", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.GetMigrations().Any()) await db.Database.MigrateAsync();
    await TabuCardSeeder.SeedAsync(db, Path.Combine(AppContext.BaseDirectory, "Data", "taboo-cards.tr.json"));
    await MuhtemelQuestionSeeder.SeedAsync(db, Path.Combine(AppContext.BaseDirectory, "Data", "kim-daha-muhtemel.tr.json"));
    await KarisikWordSeeder.SeedAsync(db, Path.Combine(AppContext.BaseDirectory, "Data", "karisik-kelimeler.tr.json"));
}

app.UseForwardedHeaders();
app.UseCors();
// Credentials are tiny: refuse big /api/auth bodies before they are read or hashed.
app.Use((http, next) =>
{
    if (!http.Request.Path.StartsWithSegments("/api/auth")) return next(http);
    if (http.Request.ContentLength > AuthEndpoints.MaxBodyBytes)
    {
        http.Response.StatusCode = StatusCodes.Status413RequestEntityTooLarge;
        return Task.CompletedTask;
    }
    if (http.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } size)
        size.MaxRequestBodySize = AuthEndpoints.MaxBodyBytes; // chunked bodies without a length
    return next(http);
});
app.UseAuthentication(); // before the rate limiter, so per-user limits can see who is calling
app.UseRateLimiter();
app.UseAuthorization();

// HEAD too: uptime monitors (UptimeRobot free) check with HEAD.
app.MapMethods("/health", ["GET", "HEAD"], async (AppDbContext db, CancellationToken ct) =>
{
    try
    {
        await db.Database.ExecuteSqlRawAsync("SELECT 1", ct);
        return Results.Ok(new { status = "ok" });
    }
    catch (Exception)
    {
        return Results.Json(new { status = "db-unavailable" }, statusCode: 503);
    }
});

app.MapAuth();
app.MapProfile();
app.MapFriends();
app.MapRooms();
app.MapHub<GameHub>("/hubs/game");

app.Run();

public partial class Program;
