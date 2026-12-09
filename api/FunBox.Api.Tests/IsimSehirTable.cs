using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Games.IsimSehir;
using Microsoft.Extensions.Time.Testing;

namespace FunBox.Api.Tests;

/// <summary>An İsim Şehir game with a host and named players, driven directly (no hub).</summary>
public class IsimSehirTable
{
    public List<IsimSehirPlayer> Players { get; } = [];
    public FakeTimeProvider Time { get; } = new(DateTimeOffset.Parse("2026-12-10T20:00:00Z"));
    public UserDto Host { get; set; }
    public IsimSehirSettings? Remembered { get; private set; }
    public IsimSehirSession Session { get; }

    /// <param name="others">Players besides the host, named p1..pN.</param>
    public IsimSehirTable(int others = 1, IsimSehirSettings? remembered = null)
    {
        Host = Add("host");
        for (var i = 1; i <= others; i++) Add($"p{i}");
        Session = new IsimSehirSession(() => Host.Id, () => Players, Time, remembered, s => Remembered = s);
    }

    public UserDto this[int i] => Players[i].User;

    public UserDto Add(string name)
    {
        var u = new UserDto(Guid.NewGuid(), name, 1000 + Players.Count, new AvatarDto("none", null));
        Players.Add(new IsimSehirPlayer(u, true));
        return u;
    }

    public void SetConnected(UserDto u, bool connected)
    {
        var i = Players.FindIndex(p => p.User.Id == u.Id);
        Players[i] = Players[i] with { Connected = connected };
        Session.OnPlayerConnectionChanged(u.Id, connected);
    }

    public Task<string?> Act(UserDto u, string action, object? payload = null) =>
        Session.HandleAsync(u.Id, action, JsonSerializer.SerializeToElement(payload ?? new { }));

    public IsimSehirView View(UserDto u) => (IsimSehirView)Session.ViewFor(u.Id)!;

    public IsimSehirView V => View(Host);

    public async Task Begin(object? settings = null)
    {
        if (settings is not null) Assert.Null(await Act(Host, "settings", settings));
        Assert.Null(await Act(Host, "begin"));
    }
}
