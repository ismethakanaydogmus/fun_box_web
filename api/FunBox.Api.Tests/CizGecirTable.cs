using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Games.CizGecir;
using Microsoft.Extensions.Time.Testing;

namespace FunBox.Api.Tests;

/// <summary>A Çiz Geçir game with a host and players p1..pN, driven directly (no hub). Play order is host, p1, p2, …</summary>
public class CizGecirTable
{
    public List<CizPlayer> Players { get; } = [];
    public FakeTimeProvider Time { get; } = new(DateTimeOffset.Parse("2026-12-11T20:00:00Z"));
    public UserDto Host { get; set; }
    public CizSettings? Remembered { get; private set; }
    public CizGecirSession Session { get; }

    public CizGecirTable(int others = 2, CizSettings? remembered = null)
    {
        Host = Add("host");
        for (var i = 1; i <= others; i++) Add($"p{i}");
        Session = new CizGecirSession(() => Host.Id, () => Players, Time, remembered, s => Remembered = s, users => [.. users], _ => 0);
    }

    public UserDto this[int i] => Players[i].User;

    public UserDto Add(string name)
    {
        var u = new UserDto(Guid.NewGuid(), name, 1000 + Players.Count, new AvatarDto("none", null));
        Players.Add(new CizPlayer(u, true));
        return u;
    }

    public void Remove(UserDto u) => Players.RemoveAll(p => p.User.Id == u.Id);

    public void Readd(UserDto u) => Players.Add(new CizPlayer(u, true));

    public void SetConnected(UserDto u, bool connected)
    {
        var i = Players.FindIndex(p => p.User.Id == u.Id);
        Players[i] = Players[i] with { Connected = connected };
        Session.OnPlayerConnectionChanged(u.Id, connected);
    }

    public Task<string?> Act(UserDto u, string action, object? payload = null) =>
        Session.HandleAsync(u.Id, action, JsonSerializer.SerializeToElement(payload ?? new { }));

    public async Task<string?> Begin(CizSettings? settings = null)
    {
        if (settings is not null) Assert.Null(await Act(Host, "settings", new { pace = settings.Pace, length = settings.Length }));
        return await Act(Host, "begin");
    }

    public Task<string?> Write(UserDto u, string text) => Act(u, "submit", new { step = V.Step, text });

    /// <summary>A drawing of <paramref name="strokes"/> short lines (0 strokes is a blank drawing).</summary>
    public static object Drawing(int strokes = 1) =>
        new { ops = Enumerable.Range(0, strokes).Select(i => new { t = "s", c = 0, w = 1, p = new[] { i % 800, 10, i % 800, 20 } }).ToArray() };

    public Task<string?> Draw(UserDto u, int strokes = 1) => Act(u, "submit", new { step = V.Step, drawing = Drawing(strokes) });

    public Task<string?> Edit(UserDto u) => Act(u, "edit", new { step = V.Step });

    /// <summary>Every player still in the room does the step: writes "{name} {step}" or draws one line.</summary>
    public async Task AllDo()
    {
        var kind = V.Kind;
        foreach (var p in Order.Where(p => Players.Any(x => x.User.Id == p.Id)).ToList())
            Assert.Null(kind == "draw" ? await Draw(p) : await Write(p, $"{p.Username} {V.Step}"));
    }

    /// <summary>Lets the step's time and the grace period run out, then ticks.</summary>
    public bool TimeUp()
    {
        Time.Advance(TimeSpan.FromMilliseconds(V.RemainingMs ?? 0) + CizGecirSession.Grace);
        return Session.Tick();
    }

    public CizView View(UserDto u) => (CizView)Session.ViewFor(u.Id)!;
    public CizView V => View(Host);
    public List<UserDto> Order => V.Players;
    public MyTask Task(UserDto u) => View(u).Task!;
}
