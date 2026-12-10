using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Games.KarisikKelimeler;
using Microsoft.Extensions.Time.Testing;

namespace FunBox.Api.Tests;

/// <summary>A Karışık Kelimeler game with a host and named players, driven directly (no hub).</summary>
public class KarisikTable
{
    public List<KarisikPlayer> Players { get; } = [];
    public FakeTimeProvider Time { get; } = new(DateTimeOffset.Parse("2026-12-10T20:00:00Z"));
    public FakeKarisikWords Words { get; }
    public UserDto Host { get; set; }
    public KarisikSettings? Remembered { get; private set; }
    public KarisikSession Session { get; }

    /// <param name="others">Players besides the host, named p1..pN.</param>
    /// <param name="words">The pool, handed out in order (by band).</param>
    public KarisikTable(int others = 1, KarisikSettings? remembered = null, string[]? words = null)
    {
        Words = new FakeKarisikWords(words ?? ["kalem", "pencere", "kütüphane", "deniz", "kelebek", "buzdolabı", "masa", "bardak", "yumurtacı", "kitap"]);
        Host = Add("host");
        for (var i = 1; i <= others; i++) Add($"p{i}");
        // Band order: a fixed "random" that keeps Short, Medium, Long.
        Session = new KarisikSession(() => Host.Id, () => Players, Words, Time, remembered, s => Remembered = s, n => n - 1);
    }

    public UserDto this[int i] => Players[i].User;

    public UserDto Add(string name)
    {
        var u = new UserDto(Guid.NewGuid(), name, 1000 + Players.Count, new AvatarDto("none", null));
        Players.Add(new KarisikPlayer(u, true));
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

    /// <summary>Guesses for the round shown now, after letting the 1 s wait between guesses pass.</summary>
    public Task<string?> Guess(UserDto u, string text, bool wait = true)
    {
        if (wait) Time.Advance(TimeSpan.FromSeconds(1));
        return Act(u, "guess", new { round = V.Round, text });
    }

    public Task<string?> Next() => Act(Host, "next", new { round = V.Round });

    public KarisikView View(UserDto u) => (KarisikView)Session.ViewFor(u.Id)!;

    public KarisikView V => View(Host);

    public async Task Begin(object? settings = null)
    {
        if (settings is not null) Assert.Null(await Act(Host, "settings", settings));
        Assert.Null(await Act(Host, "begin"));
    }

    /// <summary>Lets the round's time run out.</summary>
    public void TimeUp()
    {
        Time.Advance(TimeSpan.FromMilliseconds(V.RemainingMs));
        Session.Tick();
        Assert.Equal("roundOver", V.Stage);
    }
}
