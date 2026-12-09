using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Games.KimDahaMuhtemel;
using Microsoft.Extensions.Time.Testing;

namespace FunBox.Api.Tests;

/// <summary>A Kim Daha Muhtemel game with a host and named players, driven directly (no hub).</summary>
public class MuhtemelTable
{
    public List<MuhtemelPlayer> Players { get; } = [];
    public FakeTimeProvider Time { get; } = new(DateTimeOffset.Parse("2026-12-10T20:00:00Z"));
    public FakeMuhtemelQuestions Questions { get; }
    public UserDto Host { get; set; }
    public MuhtemelSettings? Remembered { get; private set; }
    public MuhtemelSession Session { get; }

    /// <param name="others">Players besides the host, named p1..pN.</param>
    /// <param name="questions">How many questions the pool holds.</param>
    public MuhtemelTable(int others = 2, MuhtemelSettings? remembered = null, int questions = 100)
    {
        Questions = new(questions);
        Host = Add("host");
        for (var i = 1; i <= others; i++) Add($"p{i}");
        Session = new MuhtemelSession(() => Host.Id, () => Players, Questions, Time, remembered, s => Remembered = s);
    }

    public UserDto this[int i] => Players[i].User;

    public UserDto Add(string name)
    {
        var u = new UserDto(Guid.NewGuid(), name, 1000 + Players.Count, new AvatarDto("none", null));
        Players.Add(new MuhtemelPlayer(u, true));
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

    public Task<string?> Vote(UserDto voter, UserDto target) => Act(voter, "vote", new { round = V.Round, target = target.Id });

    /// <summary>The host moves on from the result shown now.</summary>
    public Task<string?> Next() => Act(Host, "next", new { round = V.Round });

    public MuhtemelView View(UserDto u) => (MuhtemelView)Session.ViewFor(u.Id)!;

    public MuhtemelView V => View(Host);

    public async Task Begin(object? settings = null)
    {
        if (settings is not null) Assert.Null(await Act(Host, "settings", settings));
        Assert.Null(await Act(Host, "begin"));
    }

    /// <summary>Votes as given (voter index → target index), then lets the time run out so the round closes.</summary>
    public async Task Round(params (int voter, int target)[] votes)
    {
        foreach (var (v, t) in votes) Assert.Null(await Vote(this[v], this[t]));
        if (V.Stage == "voting")
        {
            Time.Advance(TimeSpan.FromSeconds(V.Settings.Seconds));
            Session.Tick();
        }
        Assert.Equal("result", V.Stage);
    }
}
