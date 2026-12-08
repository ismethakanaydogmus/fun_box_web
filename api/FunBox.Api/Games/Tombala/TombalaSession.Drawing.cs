using System.Text.Json;
using FunBox.Api.Common;

namespace FunBox.Api.Games.Tombala;

public sealed partial class TombalaSession
{
    public static readonly TimeSpan DrawCooldown = TimeSpan.FromSeconds(3);
    public static readonly TimeSpan ClaimLock = TimeSpan.FromSeconds(15);
    private const int Tombala = 3;

    private readonly HashSet<Guid> _participants = [];
    private readonly Dictionary<Guid, List<HashSet<int>>> _marks = [];
    private readonly List<int> _drawn = [];
    private readonly HashSet<int> _drawnSet = [];
    private readonly List<Winner> _winners = [];
    private readonly Dictionary<int, int> _wonAtDraw = []; // stage → draw count of the interval it was won in
    private readonly Dictionary<(Guid user, int stage), DateTimeOffset> _lockEnd = [];
    private DateTimeOffset? _lastDrawAt;
    private int[] _order = [];

    private bool TombalaWon => _wonAtDraw.ContainsKey(Tombala);

    private string? HandleDrawing(Guid userId, string action, JsonElement payload)
    {
        if (action is not ("draw" or "mark" or "unmark" or "claim")) return "Bilinmeyen işlem.";
        if (Stage == "setup") return "Çekiliş henüz başlamadı.";
        if (action == "draw") return Draw(userId);
        if (!_participants.Contains(userId)) return "Bu oyunda kartın yok.";
        return action switch
        {
            "mark" => Mark(userId, payload, add: true),
            "unmark" => Mark(userId, payload, add: false),
            _ => Claim(userId),
        };
    }

    private string? Draw(Guid userId)
    {
        if (userId != hostId()) return "Sayıyı yalnızca oda sahibi çeker.";
        var now = time.GetUtcNow();
        if (_lastDrawAt is { } last && now - last < DrawCooldown) return "Herkes işaretlesin, biraz bekle.";
        if (BlockedUntil(now) > now) return "Biri çinko yapmak üzere, biraz bekle.";
        if (TombalaWon)
        {
            IsFinished = true; // the interval Tombala was won in is now closed
            return null;
        }
        if (_drawn.Count == _order.Length) return "Tüm sayılar çekildi.";
        var n = _order[_drawn.Count];
        _drawn.Add(n);
        _drawnSet.Add(n);
        _lastDrawAt = now;
        return null;
    }

    private string? Mark(Guid userId, JsonElement payload, bool add)
    {
        var cards = _cards[userId];
        if (IntProp(payload, "card") is not { } i || i < 0 || i >= cards.Count) return "Kart bulunamadı.";
        if (IntProp(payload, "number") is not { } n || !cards[i].Numbers.Contains(n)) return "Bu sayı kartında yok.";
        if (!add)
        {
            _marks[userId][i].Remove(n);
            return null;
        }
        if (!_drawnSet.Contains(n)) return "Bu sayı henüz çekilmedi.";
        _marks[userId][i].Add(n);
        var lockEnd = time.GetUtcNow() + ClaimLock;
        foreach (var stage in Claimable(userId)) _lockEnd.TryAdd((userId, stage), lockEnd); // first time only
        return null;
    }

    private string? Claim(Guid userId)
    {
        var stages = Claimable(userId);
        if (stages.Count == 0) return "Çinko yok.";
        foreach (var stage in stages)
        {
            var card = Enumerable.Range(0, _cards[userId].Count).First(i => CompleteRows(userId, i) >= stage);
            _winners.Add(new Winner(stage, member(userId) ?? _profiles[userId], card, Snapshot(userId, card)));
            _wonAtDraw.TryAdd(stage, _drawn.Count);
        }
        return null;
    }

    /// <summary>Stages this player may claim now: satisfied, not yet won (or won in this same interval), not already theirs.</summary>
    private List<int> Claimable(Guid userId)
    {
        if (!_participants.Contains(userId)) return [];
        var best = Enumerable.Range(0, _cards[userId].Count).Max(i => CompleteRows(userId, i));
        return Enumerable.Range(1, best)
            .Where(stage => !_wonAtDraw.TryGetValue(stage, out var at) || at == _drawn.Count)
            .Where(stage => !_winners.Any(w => w.Stage == stage && w.User.Id == userId))
            .ToList();
    }

    private int CompleteRows(Guid userId, int card)
    {
        var marks = _marks[userId][card];
        return Enumerable.Range(0, 3).Count(r => _cards[userId][card].RowNumbers(r).All(marks.Contains));
    }

    /// <summary>Latest end of a 15 s lock whose button is still showing.</summary>
    private DateTimeOffset BlockedUntil(DateTimeOffset now) =>
        _lockEnd.Where(kv => kv.Value > now && Claimable(kv.Key.user).Contains(kv.Key.stage))
            .Select(kv => kv.Value)
            .DefaultIfEmpty(now)
            .Max();

    private MarkedCard Snapshot(Guid userId, int card) => new(_cards[userId][card].Rows, [.. _marks[userId][card].Order()]);

    private TombalaDrawState DrawStateFor(Guid userId)
    {
        var now = time.GetUtcNow();
        var participant = _participants.Contains(userId);
        var cooldown = _lastDrawAt is { } last ? last + DrawCooldown - now : TimeSpan.Zero;
        return new TombalaDrawState(
            [.. _drawn],
            participant,
            participant ? Enumerable.Range(0, _cards[userId].Count).Select(i => Snapshot(userId, i)).ToList() : [],
            Claimable(userId),
            [.. _winners],
            Math.Max(0, (int)cooldown.TotalMilliseconds),
            Math.Max(0, (int)(BlockedUntil(now) - now).TotalMilliseconds),
            TombalaWon);
    }
}
