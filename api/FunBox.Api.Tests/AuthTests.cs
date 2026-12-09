using Microsoft.Extensions.DependencyInjection;
using FunBox.Api.Data;
using System.Net;
using System.Net.Http.Json;
using FunBox.Api.Common;

namespace FunBox.Api.Tests;

[Collection("api")]
public class AuthTests(ApiFactory api)
{
    private static string Uniq(string prefix = "u") => prefix + Guid.NewGuid().ToString("N")[..10];

    [Fact]
    public async Task Register_ReturnsTokenAndTagInRange()
    {
        var res = await api.RegisterAsync(Uniq());

        Assert.False(string.IsNullOrEmpty(res.Token));
        Assert.InRange(res.User.Tag, 1000, 9999);
        Assert.Equal("none", res.User.Avatar.Kind);
    }

    [Fact]
    public async Task Register_TurkishCaseVariants_Conflict()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        await api.RegisterAsync("İlker" + suffix);

        var res = await api.NewClient().PostAsJsonAsync("/api/auth/register",
            new { username = "ilker" + suffix, password = "secret1" });

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
    }

    [Fact]
    public async Task Register_DotlessCapitalI_IsSeparateName()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        await api.RegisterAsync("ilker" + suffix);

        var res = await api.NewClient().PostAsJsonAsync("/api/auth/register",
            new { username = "ILKER" + suffix.ToUpperInvariant(), password = "secret1" });

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task Register_TrailingNewline_Returns400()
    {
        var res = await api.NewClient().PostAsJsonAsync("/api/auth/register", new { username = "ilker\n", password = "secret1" });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task UsernameAvailable_DoesNotUseUpLoginLimit()
    {
        var client = api.NewClient();
        for (var i = 0; i < 15; i++)
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/auth/username-available?u=name{i}xx")).StatusCode);

        var login = await client.PostAsJsonAsync("/api/auth/login", new { username = "nobody_y", password = "secret1" });

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Register_ConcurrentSameName_OneSucceedsOneConflicts()
    {
        var name = Uniq();
        var calls = Enumerable.Range(0, 2).Select(_ =>
            api.NewClient().PostAsJsonAsync("/api/auth/register", new { username = name, password = "secret1" }));

        var codes = (await Task.WhenAll(calls)).Select(r => r.StatusCode).OrderBy(c => c).ToArray();

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], codes);
    }

    [Fact]
    public async Task Register_ShortPassword_Returns400()
    {
        var res = await api.NewClient().PostAsJsonAsync("/api/auth/register", new { username = Uniq(), password = "12345" });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Register_InvalidUsername_Returns400()
    {
        var res = await api.NewClient().PostAsJsonAsync("/api/auth/register", new { username = "a b", password = "secret1" });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        var name = Uniq();
        await api.RegisterAsync(name);

        var res = await api.NewClient().PostAsJsonAsync("/api/auth/login", new { username = name, password = "wrong12" });

        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Login_IsCaseInsensitiveOnUsername()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        await api.RegisterAsync("İlker" + suffix);

        var res = await api.NewClient().PostAsJsonAsync("/api/auth/login", new { username = "ilker" + suffix, password = "secret1" });

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Equal("İlker" + suffix, body!.User.Username);
    }

    [Fact]
    public async Task Me_WithToken_ReturnsUser()
    {
        var reg = await api.RegisterAsync(Uniq());

        var me = await api.CreateAuthedClient(reg.Token).GetFromJsonAsync<UserDto>("/api/me");

        Assert.Equal(reg.User.Id, me!.Id);
        Assert.Equal(reg.User.Tag, me.Tag);
    }

    [Fact]
    public async Task Me_WithoutToken_Returns401()
    {
        var res = await api.NewClient().GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task UsernameAvailable_ReflectsState()
    {
        var name = Uniq();
        var client = api.NewClient();

        var before = await client.GetFromJsonAsync<Dictionary<string, bool>>($"/api/auth/username-available?u={name}");
        await api.RegisterAsync(name);
        var after = await client.GetFromJsonAsync<Dictionary<string, bool>>($"/api/auth/username-available?u={name.ToUpperInvariant()}");
        var invalid = await client.GetFromJsonAsync<Dictionary<string, bool>>("/api/auth/username-available?u=a");

        Assert.True(before!["available"]);
        Assert.True(before["valid"]);
        Assert.False(after!["available"]);
        Assert.False(invalid!["valid"]);
    }

    [Fact]
    public async Task Auth_RateLimited_After10PerMinute()
    {
        var client = api.NewClient();
        HttpStatusCode last = default;
        for (var i = 0; i < 11; i++)
        {
            var r = await client.PostAsJsonAsync("/api/auth/login", new { username = "nobody_x", password = "secret1" });
            last = r.StatusCode;
            if (i < 10) Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, last);
    }

    [Fact]
    public async Task Tags_AreNotUniqueSiteWide_SoSignupNeverRunsOutOfTags()
    {
        var a = await api.RegisterAsync(Uniq());
        var b = await api.RegisterAsync(Uniq());
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.FindAsync(b.User.Id);
        user!.Tag = a.User.Tag;

        await db.SaveChangesAsync(); // two people may share a tag; the username keeps them apart
    }

    [Fact]
    public async Task Register_PasswordOver128Characters_Rejected()
    {
        var res = await api.NewClient().PostAsJsonAsync("/api/auth/register", new { username = Uniq(), password = new string('x', 129) });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("Şifre en fazla 128 karakter olabilir.", body!.Error);
    }

    [Fact]
    public async Task Login_HugeBody_RejectedBeforeReading()
    {
        var res = await api.NewClient().PostAsJsonAsync("/api/auth/login", new { username = "a", password = new string('x', 10_000) });
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, res.StatusCode);
    }

    [Fact]
    public async Task Token_LastsSevenDays()
    {
        var token = (await api.RegisterAsync(Uniq())).Token;
        var jwt = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal(TimeSpan.FromDays(7), jwt.ValidTo - jwt.ValidFrom);
    }

    [Fact]
    public async Task Refresh_ReturnsAFreshTokenAndTheUser()
    {
        var reg = await api.RegisterAsync(Uniq());
        api.Time.Advance(TimeSpan.FromDays(1));

        var res = await api.CreateAuthedClient(reg.Token).PostAsync("/api/auth/refresh", null);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = (await res.Content.ReadFromJsonAsync<AuthResponse>())!;
        Assert.Equal(reg.User.Id, body.User.Id);
        var oldExp = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(reg.Token).ValidTo;
        var newExp = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(body.Token).ValidTo;
        Assert.Equal(TimeSpan.FromDays(1), newExp - oldExp);
    }

    [Fact]
    public async Task Refresh_WithoutToken_401()
    {
        var res = await api.NewClient().PostAsync("/api/auth/refresh", null);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }
}
