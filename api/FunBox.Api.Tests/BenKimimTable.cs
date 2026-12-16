using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Games.BenKimim;
using Microsoft.Extensions.Time.Testing;

namespace FunBox.Api.Tests;

/// <summary>A Ben Kimim game with a host and players p1..pN, driven directly (no hub). Seat order is room order.</summary>
public class BenKimimTable
{
    public List<BkPlayer> Players { get; } = [];
    public FakeTimeProvider Time { get; } = new(DateTimeOffset.Parse("2026-12-16T20:00:00Z"));
    public UserDto Host { get; }
    public BkSettings? Remembered { get; private set; }
    public BenKimimSession Session { get; }
    private UserDto? _watcher;

    public BenKimimTable(int others = 2, BkSettings? remembered = null)
    {
        Host = Add("host");
        for (var i = 1; i <= others; i++) Add($"p{i}");
        Session = new BenKimimSession(() => Host.Id, () => Players, Time, remembered, s => Remembered = s, ids => [.. ids], new Random(1).Next);
    }

    public UserDto this[int i] => Players[i].User;

    public UserDto Add(string name)
    {
        var u = new UserDto(Guid.NewGuid(), name, 2000 + Players.Count, new AvatarDto("none", null));
        Players.Add(new BkPlayer(u, true));
        return u;
    }

    public void Remove(UserDto u) => Players.RemoveAll(p => p.User.Id == u.Id);
    public void Rejoin(UserDto u) => Players.Add(new BkPlayer(u, true));

    public void SetConnected(UserDto u, bool connected)
    {
        var i = Players.FindIndex(p => p.User.Id == u.Id);
        Players[i] = Players[i] with { Connected = connected };
        Session.OnPlayerConnectionChanged(u.Id, connected);
    }

    // ---------- acting ----------

    public Task<string?> Act(UserDto u, string action, object? payload = null) =>
        Session.HandleAsync(u.Id, action, JsonSerializer.SerializeToElement(payload ?? new { }));

    public async Task<string?> Begin(BkSettings? settings = null)
    {
        if (settings is not null) Assert.Null(await Act(Host, "settings", new { hands = settings.Hands, chat = settings.Chat }));
        return await Act(Host, "begin");
    }

    public Task<string?> Skip(UserDto u) => Act(u, "skip", new { hand = V.Hand, turn = V.Turn });
    public Task<string?> Guess(UserDto u, string avatar) => Act(u, "guess", new { hand = V.Hand, turn = V.Turn, avatar });
    public Task<string?> Flip(UserDto u, string avatar, bool down) => Act(u, "flip", new { hand = V.Hand, avatar, down });
    public Task<string?> Chat(UserDto u, string text) => Act(u, "chat", new { text });
    public Task<string?> Next() => Act(Host, "next", new { hand = V.Hand });

    /// <summary>Lets the turn's 150 seconds run out and ticks.</summary>
    public bool TimeUp()
    {
        Time.Advance(BenKimimSession.TurnTime);
        return Session.Tick();
    }

    /// <summary>Lets a guess's 3 seconds of suspense run out and ticks.</summary>
    public bool Reveal()
    {
        Time.Advance(BenKimimSession.SuspenseTime);
        return Session.Tick();
    }

    /// <summary>Everyone still playing guesses themselves right in turn, so the hand ends.</summary>
    public async Task FinishHand()
    {
        while (V.Stage == "playing")
        {
            var u = Players.First(p => p.User.Id == V.TurnUser).User;
            Assert.Null(await Guess(u, HeadOf(u)));
            Reveal();
        }
    }

    // ---------- reading ----------

    public BkView View(UserDto u) => (BkView)Session.ViewFor(u.Id)!;
    public BkView V => View(Host);
    public BkSeat Seat(UserDto u) => V.Seats.Single(s => s.User.Id == u.Id);

    /// <summary>Who is on this player's head, as a spectator sees it (the player's own view never says).</summary>
    public string HeadOf(UserDto u)
    {
        if (_watcher is null) _watcher = Add("watcher");
        return View(_watcher).Seats.Single(s => s.User.Id == u.Id).Avatar!;
    }

    /// <summary>Someone on the board who is not on this player's head.</summary>
    public string NotHeadOf(UserDto u) => V.Board.First(id => id != HeadOf(u));
}
