using FunBox.Api.Common;
using FunBox.Api.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FunBox.Api.Auth;

public record Credentials(string? Username, string? Password);

public static class AuthEndpoints
{
    public const int MinPasswordLength = 6;
    private static readonly PasswordHasher<User> Hasher = new();

    public static void MapAuth(this WebApplication app)
    {
        var g = app.MapGroup("/api/auth").RequireRateLimiting("auth");

        g.MapPost("/register", Register);
        g.MapPost("/login", Login);
        app.MapGet("/api/auth/username-available", async (string? u, AppDbContext db, CancellationToken ct) =>
        {
            if (!UsernameRules.IsValid(u)) return Results.Ok(new { available = false, valid = false });
            var norm = UsernameRules.Normalize(u!);
            var taken = await db.Users.AnyAsync(x => x.UsernameNormalized == norm, ct);
            return Results.Ok(new { available = !taken, valid = true });
        }).RequireRateLimiting("availability");

        app.MapGet("/api/me", async (HttpContext http, AppDbContext db, CancellationToken ct) =>
        {
            var user = await db.Users.FindAsync([http.User.UserId()], ct);
            return user is null ? Results.Unauthorized() : Results.Ok(user.ToDto());
        }).RequireAuthorization();
    }

    private static async Task<IResult> Register(Credentials body, AppDbContext db, TokenService tokens, TimeProvider time, CancellationToken ct)
    {
        if (!UsernameRules.IsValid(body.Username))
            return Results.BadRequest(new ErrorResponse("Kullanıcı adı 3–20 karakter olmalı; harf, rakam ve _ kullanılabilir."));
        if (body.Password is null || body.Password.Length < MinPasswordLength)
            return Results.BadRequest(new ErrorResponse($"Şifre en az {MinPasswordLength} karakter olmalı."));

        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = body.Username!,
            UsernameNormalized = UsernameRules.Normalize(body.Username!),
            CreatedAt = time.GetUtcNow(),
        };
        user.PasswordHash = Hasher.HashPassword(user, body.Password);

        for (var attempt = 0; ; attempt++)
        {
            user.Tag = await TagGenerator.NextAsync(db, ct);
            db.Users.Add(user);
            try
            {
                await db.SaveChangesAsync(ct);
                return Results.Ok(new AuthResponse(tokens.Create(user), user.ToDto()));
            }
            catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg)
            {
                db.Entry(user).State = EntityState.Detached;
                if (pg.ConstraintName?.Contains("UsernameNormalized") == true)
                    return Results.Conflict(new ErrorResponse("Bu kullanıcı adı alınmış"));
                if (attempt >= 5) throw;
                // Tag collision with a concurrent registration: pick another tag.
            }
        }
    }

    private static async Task<IResult> Login(Credentials body, AppDbContext db, TokenService tokens, CancellationToken ct)
    {
        var unauthorized = Results.Json(new ErrorResponse("Kullanıcı adı veya şifre hatalı"), statusCode: 401);
        if (!UsernameRules.IsValid(body.Username) || string.IsNullOrEmpty(body.Password)) return unauthorized;

        var norm = UsernameRules.Normalize(body.Username!);
        var user = await db.Users.FirstOrDefaultAsync(u => u.UsernameNormalized == norm, ct);
        if (user is null) return unauthorized;

        var result = Hasher.VerifyHashedPassword(user, user.PasswordHash, body.Password);
        if (result == PasswordVerificationResult.Failed) return unauthorized;
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = Hasher.HashPassword(user, body.Password);
            await db.SaveChangesAsync(ct);
        }

        return Results.Ok(new AuthResponse(tokens.Create(user), user.ToDto()));
    }
}
