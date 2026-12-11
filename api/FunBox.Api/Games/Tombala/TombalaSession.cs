using System.Security.Cryptography;
using System.Text.Json;
using FunBox.Api.Common;

namespace FunBox.Api.Games.Tombala;

/// <summary>
/// One Tombala game. Stage "setup": players pick cards. Stage "drawing" (after the host's "begin"): the host draws,
/// players mark, and stages are won. All calls happen under the room gate.
/// </summary>
/// <param name="hostId">The room's current host, read on every call (the host can change mid-game).</param>
/// <param name="member">The user's profile if they are in the room right now, otherwise null.</param>
public sealed partial class TombalaSession(Func<Guid> hostId, Func<Guid, UserDto?> member, TimeProvider time, int[]? drawOrder = null)
    : IGameSession
{
    public const int MaxCards = 6, MinPlayers = 2;

    private readonly Dictionary<Guid, List<TombalaCard>> _cards = [];
    private readonly List<Guid> _cardOrder = []; // who took cards first, for a stable list
    private readonly HashSet<string> _takenKeys = [];
    private readonly Dictionary<Guid, UserDto> _profiles = [];

    public string Stage { get; private set; } = "setup";
    public bool IsFinished { get; private set; }

    public Task<string?> HandleAsync(Guid userId, string action, JsonElement payload)
    {
        if (IsFinished) return Task.FromResult<string?>("Oyun bitti.");
        if (member(userId) is not { } user) return Task.FromResult<string?>("Odada değilsin.");
        _profiles[userId] = user;
        var error = action switch
        {
            "addCard" or "removeCard" or "renewCard" or "begin" when Stage != "setup" => "Kartlar kilitlendi.",
            "addCard" => AddCard(userId),
            "removeCard" => WithCard(userId, payload, (cards, i) => { _takenKeys.Remove(cards[i].Key); cards.RemoveAt(i); }),
            "renewCard" => WithCard(userId, payload, (cards, i) => { _takenKeys.Remove(cards[i].Key); cards[i] = TombalaCards.GenerateUnique(_takenKeys); }),
            "begin" => Begin(userId),
            _ => HandleDrawing(userId, action, payload),
        };
        return Task.FromResult(error);
    }

    public void OnPlayerConnectionChanged(Guid userId, bool connected) { }

    public object? ViewFor(Guid userId)
    {
        var isHost = userId == hostId();
        var counts = _cardOrder
            .Where(id => _cards[id].Count > 0 && (Stage == "setup" ? member(id) is not null : _participants.Contains(id)))
            .Select(id => new CardCount(member(id) ?? _profiles[id], _cards[id].Count))
            .ToList();
        if (Stage == "setup")
            return new TombalaView(Stage, isHost, [.. _cards.GetValueOrDefault(userId) ?? []], counts, MaxCards, null);
        return new TombalaView(Stage, isHost, [], counts, MaxCards, DrawStateFor(userId));
    }

    private string? AddCard(Guid userId)
    {
        if (!_cards.TryGetValue(userId, out var cards))
        {
            _cards[userId] = cards = [];
            _cardOrder.Add(userId);
        }
        if (cards.Count >= MaxCards) return $"En fazla {MaxCards} kart alabilirsin.";
        cards.Add(TombalaCards.GenerateUnique(_takenKeys));
        return null;
    }

    private string? WithCard(Guid userId, JsonElement payload, Action<List<TombalaCard>, int> change)
    {
        if (!_cards.TryGetValue(userId, out var cards) || IntProp(payload, "index") is not { } i || i < 0 || i >= cards.Count)
            return "Kart bulunamadı.";
        change(cards, i);
        return null;
    }

    private string? Begin(Guid userId)
    {
        if (userId != hostId()) return "Çekilişi oda sahibi başlatır.";
        var players = _cards.Where(kv => kv.Value.Count > 0 && member(kv.Key) is not null).Select(kv => kv.Key).ToList();
        if (players.Count < MinPlayers) return "Başlamak için en az iki kişi kart almalı.";
        foreach (var id in players)
        {
            _participants.Add(id);
            _marks[id] = _cards[id].Select(_ => new HashSet<int>()).ToList();
        }
        _order = drawOrder ?? Shuffled();
        Stage = "drawing";
        return null;
    }

    private static int[] Shuffled()
    {
        var numbers = Enumerable.Range(1, 90).ToArray();
        RandomNumberGenerator.Shuffle<int>(numbers);
        return numbers;
    }

    private static int? IntProp(JsonElement payload, string name) =>
        payload.ValueKind == JsonValueKind.Object && payload.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var v) ? v : null;
}
