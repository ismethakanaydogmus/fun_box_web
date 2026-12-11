using System.Security.Cryptography;
using System.Text.Json;
using FunBox.Api.Common;

namespace FunBox.Api.Games.SonKart;

/// <summary>
/// One Son Kart game. "setup" (host picks the end and who sits) → per hand "playing" → "handOver" (hands are shown until
/// the host deals again) → … → "finished". Everything lives in memory; every call happens under the room gate.
/// The draw pile's order and other players' hands never leave this class.
/// </summary>
/// <param name="hostId">The room's current host, read on every call (the host can change mid-game).</param>
/// <param name="players">Who is in the room right now, with their connection.</param>
/// <param name="remembered">Settings from this room's previous game of this kind, if any.</param>
/// <param name="remember">Saves the settings to the room when the game begins.</param>
/// <param name="shuffle">Shuffles a pile of cards; defaults to Fisher–Yates over <see cref="RandomNumberGenerator"/>.</param>
/// <param name="random">Gives 0..n−1, for who starts the first hand.</param>
public sealed class SonKartSession(
    Func<Guid> hostId,
    Func<IReadOnlyList<SonKartPlayer>> players,
    TimeProvider time,
    SonKartSettings? remembered,
    Action<SonKartSettings> remember,
    Func<List<Card>, List<Card>>? shuffle = null,
    Func<int, int>? random = null) : IGameSession
{
    public const int MinPlayers = 2, MaxSeats = 10, HandSize = 7, CallPenalty = 2;
    public static readonly TimeSpan TurnTime = TimeSpan.FromSeconds(45);
    public static readonly int[] TargetOptions = [0, 200, 300, 500];
    private const string HostOnly = "Bunu yalnızca oda sahibi yapabilir.";
    private const string NoneToCatch = "Yakalanacak kimse yok.";

    private readonly Func<int, int> _random = random ?? RandomNumberGenerator.GetInt32;
    private readonly Func<List<Card>, List<Card>> _shuffle = shuffle ?? Shuffle;
    private SonKartSettings _settings = remembered ?? SonKartSettings.Default;

    /// <summary>In setup: who the host stood up, and who the host sat down (they keep their seat ahead of the rest).</summary>
    private readonly HashSet<Guid> _benched = [];
    private readonly List<Guid> _chosen = [];
    private readonly List<Guid> _seats = [];
    private readonly Dictionary<Guid, UserDto> _profiles = [];
    private readonly Dictionary<Guid, List<Card>> _hands = [];
    private readonly Dictionary<Guid, int> _totals = [];

    /// <summary>Index 0 is the top.</summary>
    private List<Card> _draw = [];
    /// <summary>The last card is the top.</summary>
    private readonly List<Card> _discard = [];
    private string? _color;
    private int _direction = 1;
    private int _turnIdx, _starterIdx, _handNo, _turnNo;
    private DateTimeOffset _turnEnds;
    private bool _hasDrawn;
    private Card? _drawn;
    private bool _called;
    private int _penalty;
    private Guid? _catchable;
    private int _moveSeq;
    private Move? _lastMove;
    private HandResult? _result;
    private readonly List<Guid> _winners = [];

    /// <summary>A refused action can still change the table (time ran out, someone left); the next tick must broadcast that.</summary>
    private bool _unbroadcast;

    public string Stage { get; private set; } = "setup";
    public bool IsFinished => Stage == "finished";

    private DateTimeOffset Now => time.GetUtcNow();
    private Guid TurnUser => _seats[_turnIdx];
    private Card Top => _discard[^1];

    public async Task<string?> HandleAsync(Guid userId, string action, JsonElement payload)
    {
        await Task.CompletedTask;
        if (IsFinished) return "Oyun bitti.";
        if (!players().Any(p => p.User.Id == userId)) return "Odada değilsin.";
        var changed = SyncSeats() | Expire();
        // The table ended on its own (the last rival left): answer with a broadcast, since a finished game is never ticked.
        if (IsFinished) return changed ? null : "Oyun bitti.";
        if (changed) _unbroadcast = true;
        return action switch
        {
            "settings" or "seat" or "begin" when Stage != "setup" => "Oyun başladı.",
            "settings" or "seat" or "begin" or "next" when userId != hostId() => HostOnly,
            "settings" => ChangeSettings(payload),
            "seat" => Seat(payload),
            "begin" => Begin(),
            "next" => NextHand(payload),
            "play" or "draw" or "pass" or "call" or "catch" when Stage == "setup" => "Oyun başlamadı.",
            "play" or "draw" or "pass" or "call" or "catch" when !_seats.Contains(userId) => "Bu oyunda oynamıyorsun.",
            "play" or "draw" or "pass" or "call" or "catch" when Stage != "playing" || IntProp(payload, "hand") != _handNo => "El bitti.",
            "play" => Play(userId, payload),
            "draw" => Draw(userId, payload),
            "pass" => Pass(userId, payload),
            "call" => Call(userId),
            "catch" => Catch(userId, payload),
            _ => "Bilinmeyen işlem.",
        };
    }

    // ---------- setup ----------

    private List<SonKartPlayer> Connected => players().Where(p => p.Connected).ToList();

    /// <summary>
    /// Who sits, in room order: everyone connected whom the host has not stood up, at most ten; those the host sat down
    /// come first, then the rest in room order. So with ten or fewer everyone plays, a freed seat fills by itself, and
    /// the table never grows past ten.
    /// </summary>
    private List<SonKartPlayer> Seated
    {
        get
        {
            var free = Connected.Where(p => !_benched.Contains(p.User.Id)).ToList();
            var keep = free.OrderBy(p => _chosen.Contains(p.User.Id) ? 0 : 1).Take(MaxSeats).Select(p => p.User.Id).ToHashSet();
            return free.Where(p => keep.Contains(p.User.Id)).ToList();
        }
    }

    private string? ChangeSettings(JsonElement p)
    {
        if (IntProp(p, "target") is not { } target || !TargetOptions.Contains(target)) return "Oyun sonu tek el, 200, 300 ya da 500 olmalı.";
        var stacking = BoolProp(p, "stacking") ?? _settings.Stacking;
        _settings = new SonKartSettings(target, stacking);
        return null;
    }

    private string? Seat(JsonElement p)
    {
        if (GuidProp(p, "user") is not { } user || BoolProp(p, "seated") is not { } seated) return "Bilinmeyen işlem.";
        if (!seated)
        {
            _benched.Add(user);
            _chosen.Remove(user);
            return null;
        }
        var connected = Connected;
        if (connected.All(c => c.User.Id != user)) return "Odada değilsin.";
        if (_chosen.Contains(user)) return null;
        if (connected.Count(c => _chosen.Contains(c.User.Id)) >= MaxSeats) return "En fazla 10 oyuncu oturabilir.";
        _benched.Remove(user);
        _chosen.Add(user);
        return null;
    }

    private string? Begin()
    {
        var seated = Seated;
        if (seated.Count < MinPlayers) return "En az 2 oyuncu gerekli.";
        foreach (var s in seated)
        {
            _seats.Add(s.User.Id);
            _profiles[s.User.Id] = s.User;
            _totals[s.User.Id] = 0;
        }
        remember(_settings);
        _starterIdx = _random(_seats.Count);
        Deal();
        return null;
    }

    // ---------- a hand ----------

    private void Deal()
    {
        var deck = _shuffle(SonKartCards.NewDeck());
        var at = 0;
        foreach (var id in _seats)
        {
            _hands[id] = deck.GetRange(at, HandSize);
            at += HandSize;
        }
        _draw = deck.Skip(at).ToList();
        _discard.Clear();
        // A wild may not open: wilds on top go under the pile and the first other card opens.
        var firstPlain = _draw.FindIndex(c => !SonKartCards.IsWild(c));
        _draw = [.. _draw.Skip(firstPlain), .. _draw.Take(firstPlain)];
        var open = _draw[0];
        _draw.RemoveAt(0);
        _discard.Add(open);
        _color = open.Color;
        _direction = 1;
        _penalty = 0;
        _catchable = null;
        _result = null;
        _handNo++;
        Stage = "playing";
        var first = _starterIdx;
        switch (open.Kind)
        {
            case "atla": first = Step(_starterIdx, 1); break;
            case "don": _direction = -1; break;
            case "arti2": _penalty = 2; break;
        }
        NewTurn(first);
        PenaltyAtOnce();
    }

    /// <summary>Without stacking there is nothing to answer a +2/+4 with: the player on turn draws it straight away.</summary>
    private void PenaltyAtOnce()
    {
        if (!_settings.Stacking && _penalty > 0) TakePenalty();
    }

    private int Step(int from, int steps) => ((from + _direction * steps) % _seats.Count + _seats.Count) % _seats.Count;

    private void NewTurn(int idx)
    {
        _turnIdx = idx;
        _turnNo++;
        _turnEnds = Now + TurnTime;
        _hasDrawn = false;
        _drawn = null;
        _called = false;
    }

    private void Record(Guid user, string kind, Card? card = null, int count = 0) => _lastMove = new Move(++_moveSeq, user, kind, card, count);

    /// <summary>The checks every turn action shares.</summary>
    private string? OnTurn(Guid userId, JsonElement p)
    {
        if (IntProp(p, "turn") != _turnNo) return "Sıra geçti.";
        if (userId != TurnUser) return "Sıra sende değil.";
        return null;
    }

    private bool CanStack(Card c) =>
        _settings.Stacking && (c.Kind == "arti4" || (c.Kind == "arti2" && Top.Kind == "arti2"));

    private bool Allowed(Card c) =>
        _penalty > 0 ? CanStack(c)
        : _drawn is not null ? c.Id == _drawn.Id && SonKartCards.CanPlay(c, Top, _color!)
        : SonKartCards.CanPlay(c, Top, _color!);

    private string? Play(Guid userId, JsonElement p)
    {
        if (OnTurn(userId, p) is { } refused) return refused;
        var hand = _hands[userId];
        var card = hand.FirstOrDefault(c => c.Id == IntProp(p, "card"));
        if (card is null) return "Bu kart elinde yok.";
        if (_drawn is not null && card.Id != _drawn.Id) return "Çektiğin kartı oynayabilirsin ya da pas geçebilirsin.";
        if (_penalty > 0 && !CanStack(card)) return _settings.Stacking ? "Önce cezayı çek ya da aktar." : "Önce cezayı çek.";
        if (!Allowed(card)) return "Bu kart oynanamaz.";
        var color = StrProp(p, "color");
        if (SonKartCards.IsWild(card) && !SonKartCards.Colors.Contains(color)) return "Renk seç.";

        _catchable = null;
        hand.Remove(card);
        _discard.Add(card);
        _color = SonKartCards.IsWild(card) ? color : card.Color;
        _penalty += SonKartCards.Penalty(card);
        Record(userId, "play", card);

        if (hand.Count == 0)
        {
            EndHand(userId);
            return null;
        }
        if (hand.Count == 1 && !_called && BoolProp(p, "call") != true) _catchable = userId;

        switch (card.Kind)
        {
            case "atla": NewTurn(Step(_turnIdx, 2)); break;
            case "don":
                _direction = -_direction;
                NewTurn(_seats.Count == 2 ? _turnIdx : Step(_turnIdx, 1));
                break;
            default: NewTurn(Step(_turnIdx, 1)); break;
        }
        PenaltyAtOnce();
        return null;
    }

    private string? Draw(Guid userId, JsonElement p)
    {
        if (OnTurn(userId, p) is { } refused) return refused;
        if (_penalty > 0)
        {
            TakePenalty();
            return null;
        }
        if (_hasDrawn) return "Zaten kart çektin.";
        _catchable = null;
        var got = Take(userId, 1);
        Record(userId, "draw", count: got.Count);
        if (got.Count == 1 && SonKartCards.CanPlay(got[0], Top, _color!))
        {
            _hasDrawn = true;
            _drawn = got[0];
        }
        else NewTurn(Step(_turnIdx, 1));
        return null;
    }

    private string? Pass(Guid userId, JsonElement p)
    {
        if (OnTurn(userId, p) is { } refused) return refused;
        if (!_hasDrawn) return "Önce kart çek.";
        NewTurn(Step(_turnIdx, 1));
        return null;
    }

    /// <summary>The player on turn draws what they owe and loses the turn.</summary>
    private void TakePenalty()
    {
        var who = TurnUser;
        var got = Take(who, _penalty);
        _penalty = 0;
        _catchable = null;
        Record(who, "penalty", count: got.Count);
        NewTurn(Step(_turnIdx, 1));
    }

    private string? Call(Guid userId)
    {
        if (_catchable == userId)
        {
            _catchable = null;
            Record(userId, "call");
            return null;
        }
        if (userId != TurnUser || _hands[userId].Count != 2) return "Son kart demek için iki kartın kalmalı.";
        if (!_hands[userId].Any(Allowed)) return "Son kart demek için oynayabileceğin bir kartın olmalı.";
        _called = true;
        Record(userId, "call");
        return null;
    }

    private string? Catch(Guid userId, JsonElement p)
    {
        if (_catchable is not { } target || GuidProp(p, "target") != target || target == userId) return NoneToCatch;
        _catchable = null;
        var got = Take(target, CallPenalty);
        Record(target, "catch", count: got.Count);
        return null;
    }

    /// <summary>Draws up to <paramref name="n"/> cards into a hand, turning the discards (all but the top) over when the pile runs out.</summary>
    private List<Card> Take(Guid userId, int n)
    {
        var got = new List<Card>();
        for (var i = 0; i < n; i++)
        {
            if (_draw.Count == 0 && _discard.Count > 1)
            {
                _draw = _shuffle(_discard.Take(_discard.Count - 1).ToList());
                _discard.RemoveRange(0, _discard.Count - 1);
            }
            if (_draw.Count == 0) break;
            got.Add(_draw[0]);
            _draw.RemoveAt(0);
        }
        _hands[userId].AddRange(got);
        return got;
    }

    private void EndHand(Guid winner)
    {
        if (_penalty > 0)
        {
            var next = _seats[Step(_turnIdx, 1)];
            Take(next, _penalty);
            _penalty = 0;
        }
        var hands = _seats.Select(id => new RevealedHand(id, SonKartCards.Sorted(_hands[id]), _hands[id].Sum(SonKartCards.Points))).ToList();
        var points = hands.Sum(h => h.Points);
        _totals[winner] += points;
        _result = new HandResult(winner, points, hands);
        _catchable = null;
        if (_settings.Target == 0 || _totals[winner] >= _settings.Target) Finish([winner]);
        else Stage = "handOver";
    }

    private string? NextHand(JsonElement p)
    {
        if (Stage != "handOver" || IntProp(p, "hand") != _handNo) return "Şu an sonraki el yok.";
        _starterIdx = (_starterIdx + 1) % _seats.Count;
        Deal();
        return null;
    }

    private void Finish(List<Guid> winners)
    {
        Stage = "finished";
        _winners.Clear();
        _winners.AddRange(winners);
    }

    // ---------- time and people leaving ----------

    /// <summary>When the turn's time is up: pay what is owed or draw one (unless already drawn), and move on.</summary>
    private bool Expire()
    {
        if (Stage != "playing" || Now < _turnEnds) return false;
        if (_penalty > 0) TakePenalty();
        else
        {
            var who = TurnUser;
            // Like a draw by hand, the timeout's draw ends the chance to catch whoever forgot.
            _catchable = null;
            if (!_hasDrawn) Record(who, "draw", count: Take(who, 1).Count);
            NewTurn(Step(_turnIdx, 1));
        }
        return true;
    }

    /// <summary>Takes out seated players who left the room: their cards go under the draw pile. True if anyone left.</summary>
    private bool SyncSeats()
    {
        if (Stage is "setup" or "finished") return false;
        var present = players().Select(p => p.User.Id).ToHashSet();
        var changed = false;
        for (var i = _seats.Count - 1; i >= 0; i--)
        {
            var id = _seats[i];
            if (present.Contains(id)) continue;
            changed = true;
            var onTurn = i == _turnIdx;
            _draw.AddRange(_hands[id]);
            _hands.Remove(id);
            _seats.RemoveAt(i);
            if (_catchable == id) _catchable = null;
            if (_seats.Count == 0) break;
            // The next hand starts one seat after the starter: when the starter leaves, that is whoever now holds their seat.
            if (i <= _starterIdx) _starterIdx = (_starterIdx - 1 + _seats.Count) % _seats.Count;
            if (onTurn)
            {
                // Whoever sat after the leaver in the playing direction takes the turn; any penalty is dropped with them.
                _penalty = 0;
                if (Stage == "playing") NewTurn(_direction == 1 ? i % _seats.Count : (i - 1 + _seats.Count) % _seats.Count);
                else _turnIdx = 0;
            }
            else if (i < _turnIdx) _turnIdx--;
        }
        if (changed && _seats.Count < MinPlayers) Finish([.. _seats]);
        return changed;
    }

    public bool Tick()
    {
        var changed = SyncSeats() | Expire() | _unbroadcast;
        _unbroadcast = false;
        return changed;
    }

    public void OnPlayerConnectionChanged(Guid userId, bool connected) { }

    // ---------- views ----------

    public object? ViewFor(Guid userId)
    {
        var room = players();
        var connected = room.Where(p => p.Connected).Select(p => p.User.Id).ToHashSet();
        var setup = Stage == "setup";
        var seated = setup ? Seated.Select(p => p.User.Id).ToList() : _seats;
        var profile = (Guid id) => _profiles.GetValueOrDefault(id) ?? room.First(p => p.User.Id == id).User;
        var playing = Stage == "playing";
        var mine = !setup && _hands.TryGetValue(userId, out var h) ? SonKartCards.Sorted(h) : [];
        var myTurn = playing && _seats.Count > 0 && TurnUser == userId;
        return new SonKartView(
            Stage,
            userId == hostId(),
            seated.Contains(userId),
            _settings,
            seated.Select(id => new SeatView(
                profile(id),
                setup ? 0 : _hands.GetValueOrDefault(id)?.Count ?? 0,
                _totals.GetValueOrDefault(id),
                connected.Contains(id),
                !setup && _hands.GetValueOrDefault(id)?.Count == 1)).ToList(),
            mine,
            myTurn ? mine.Where(Allowed).Select(c => c.Id).ToList() : [],
            setup ? null : _discard.LastOrDefault(),
            setup ? [] : _discard.Take(_discard.Count - 1).TakeLast(2).Reverse().ToList(),
            setup ? null : _color,
            _direction,
            playing ? TurnUser : null,
            _handNo,
            _turnNo,
            playing ? (int)Math.Max(0, (_turnEnds - Now).TotalMilliseconds) : 0,
            _penalty,
            myTurn ? _drawn?.Id : null,
            _catchable,
            _draw.Count,
            _lastMove,
            _result,
            [.. _winners],
            setup ? [.. Seated.Select(p => p.User), .. Connected.Where(p => !Seated.Contains(p)).Select(p => p.User)] : []);
    }

    // ---------- helpers ----------

    private static List<Card> Shuffle(List<Card> cards)
    {
        var a = cards.ToList();
        for (var i = a.Count - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (a[i], a[j]) = (a[j], a[i]);
        }
        return a;
    }

    private static int? IntProp(JsonElement p, string name) =>
        p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : null;

    private static string? StrProp(JsonElement p, string name) =>
        p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static bool? BoolProp(JsonElement p, string name) =>
        p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False ? v.GetBoolean() : null;

    private static Guid? GuidProp(JsonElement p, string name) =>
        p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && Guid.TryParse(v.GetString(), out var g) ? g : null;
}
