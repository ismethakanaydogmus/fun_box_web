using System.Net.Http.Json;
using FunBox.Api.Common;
using FunBox.Api.Games;
using FunBox.Api.Profile;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Testcontainers.PostgreSql;

namespace FunBox.Api.Tests;

public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public FakeTimeProvider Time { get; } = new(DateTimeOffset.Parse("2026-12-08T12:00:00Z"));
    public FakeAvatarStorage Avatars { get; } = new();
    public const string WebOrigin = "https://funbox.test";

    public async Task InitializeAsync() => await _db.StartAsync();

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _db.DisposeAsync();
    }

    /// <summary>Client with its own fake client IP, so per-IP rate limits don't leak between tests.</summary>
    public HttpClient NewClient()
    {
        var c = CreateClient();
        var b = Random.Shared.Next(1, 255);
        c.DefaultRequestHeaders.Add("X-Forwarded-For", $"10.{Random.Shared.Next(255)}.{Random.Shared.Next(255)}.{b}");
        return c;
    }

    public HttpClient CreateAuthedClient(string token)
    {
        var c = NewClient();
        c.DefaultRequestHeaders.Authorization = new("Bearer", token);
        return c;
    }

    public async Task<AuthResponse> RegisterAsync(string username, string password = "secret1")
    {
        var res = await NewClient().PostAsJsonAsync("/api/auth/register", new { username, password });
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _db.GetConnectionString());
        builder.UseSetting("Cors:Origins", WebOrigin);
        builder.UseSetting("Jwt:Key", "test-key-test-key-test-key-test-key-0123456789");
        builder.ConfigureServices(s =>
        {
            s.RemoveAll<TimeProvider>();
            s.AddSingleton<TimeProvider>(Time);
            s.RemoveAll<IAvatarStorage>();
            s.AddSingleton<IAvatarStorage>(Avatars);
            s.AddSingleton<IGameModule, FakeGameModule>();
        });
    }
}

[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiFactory>;
