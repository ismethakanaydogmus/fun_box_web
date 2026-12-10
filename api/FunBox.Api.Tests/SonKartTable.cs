using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Games.SonKart;
using Microsoft.Extensions.Time.Testing;

namespace FunBox.Api.Tests;

/// <summary>A Son Kart game with a host and named players, driven directly (no hub), with a deck we stack.</summary>
public class SonKartTable
{
    public List<SonKartPlayer> Players { get; } = [];
    public FakeTimeProvider Time { get; } = new(DateTimeOffset.Parse("2026-12-11T20:00:00Z"));
    public UserDto Host { get; set; }
    public SonKartSettings? Remembered { get; private set; }
    public SonKartSession Session { get; }
    private readonly Queue<List<string>> _stacks = new();

    /// <param name="others">Players besides the host, named p1..pN. The host starts the first hand.</param>
    public SonKartTable(int others = 1, SonKartSettings? remembered = null)
    {
        Host = Add("host");
        for (var i = 1; i <= others; i++) Add($"p{i}");
        Session = new SonKartSession(() => Host.Id, () => Players, Time, remembered, s => Remembered = s, Shuffle, _ => 0);
    }

    public UserDto this[int i] => Players[i].User;

    public UserDto Add(string name)
    {
        var u = new UserDto(Guid.NewGuid(), name, 1000 + Players.Count, new AvatarDto("none", null));
        Players.Add(new SonKartPlayer(u, true));
        return u;
    }

    public void Remove(UserDto u) => Players.RemoveAll(p => p.User.Id == u.Id);

    public void SetConnected(UserDto u, bool connected)
    {
        var i = Players.FindIndex(p => p.User.Id == u.Id);
        Players[i] = Players[i] with { Connected = connected };
        Session.OnPlayerConnectionChanged(u.Id, connected);
    }

    // ---------- the deck ----------

    private static readonly string[] Fillers =
        [.. Enumerable.Range(1, 9).Reverse().SelectMany(n => new[] { $"m{n}", $"m{n}" }), .. Enumerable.Range(1, 9).Reverse().SelectMany(n => new[] { $"h{n}", $"h{n}" })];

    /// <summary>
    /// Stacks the next shuffle: each seat's 7 cards in seat order (short hands are padded with high Mürdüm then Hardal
    /// numbers), then the opening card, then the top of the draw pile. Every other card follows in deck order.
    /// </summary>
    public void Deal(string open, string[][] hands, params string[] drawTop)
    {
        var fill = new Queue<string>(Fillers.Where(f => !hands.Any(h => h.Contains(f)) && f != open && !drawTop.Contains(f)));
        var order = new List<string>();
        foreach (var h in hands) order.AddRange(h.Concat(Enumerable.Range(0, 7 - h.Length).Select(_ => fill.Dequeue())));
        order.Add(open);
        order.AddRange(drawTop);
        _stacks.Enqueue(order);
    }

    private List<Card> Shuffle(List<Card> cards)
    {
        if (_stacks.Count == 0) return cards;
        var rest = cards.ToList();
        var result = new List<Card>();
        foreach (var spec in _stacks.Dequeue())
        {
            var i = rest.FindIndex(c => Matches(c, spec));
            if (i < 0) throw new InvalidOperationException($"no card {spec} left");
            result.Add(rest[i]);
            rest.RemoveAt(i);
        }
        return [.. result, .. rest];
    }

    public static bool Matches(Card c, string spec) => spec switch
    {
        "renk" => c.Kind == "renk",
        "+4" => c.Kind == "arti4",
        _ => c.Color == (spec[0] switch { 'k' => "kiremit", 'h' => "hardal", 'c' => "cuha", _ => "murdum" })
             && (spec[1..] switch
             {
                 "-atla" => c.Kind == "atla",
                 "-don" => c.Kind == "don",
                 "+2" => c.Kind == "arti2",
                 var n => c.Kind == "sayi" && c.Number == int.Parse(n),
             }),
    };

    // ---------- acting ----------

    public Task<string?> Act(UserDto u, string action, object? payload = null) =>
        Session.HandleAsync(u.Id, action, JsonSerializer.SerializeToElement(payload ?? new { }));

    public async Task<string?> Begin(SonKartSettings? settings = null)
    {
        if (settings is not null) Assert.Null(await Act(Host, "settings", new { target = settings.Target, stacking = settings.Stacking }));
        return await Act(Host, "begin");
    }

    public Card Card(UserDto u, string spec) => Hand(u).First(c => Matches(c, spec));

    public Task<string?> Play(UserDto u, string spec, string? color = null, bool call = false) =>
        Act(u, "play", new { hand = V.HandNo, turn = V.Turn, card = Card(u, spec).Id, color, call });

    public Task<string?> Draw(UserDto u) => Act(u, "draw", new { hand = V.HandNo, turn = V.Turn });
    public Task<string?> Pass(UserDto u) => Act(u, "pass", new { hand = V.HandNo, turn = V.Turn });
    public Task<string?> Call(UserDto u) => Act(u, "call", new { hand = V.HandNo });
    public Task<string?> Catch(UserDto u, UserDto target) => Act(u, "catch", new { hand = V.HandNo, target = target.Id });
    public Task<string?> Next() => Act(Host, "next", new { hand = V.HandNo });

    /// <summary>Lets the turn's 45 seconds run out and ticks.</summary>
    public bool TimeUp()
    {
        Time.Advance(TimeSpan.FromSeconds(45));
        return Session.Tick();
    }

    public SonKartView View(UserDto u) => (SonKartView)Session.ViewFor(u.Id)!;
    public SonKartView V => View(Host);
    public List<Card> Hand(UserDto u) => View(u).Hand;
    public int Count(UserDto u) => V.Seats.Single(s => s.User.Id == u.Id).Cards;
    public int Total(UserDto u) => V.Seats.Single(s => s.User.Id == u.Id).Total;
}
