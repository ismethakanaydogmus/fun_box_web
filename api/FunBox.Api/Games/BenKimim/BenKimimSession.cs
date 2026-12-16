using System.Security.Cryptography;
using System.Text.Json;
using FunBox.Api.Common;

namespace FunBox.Api.Games.BenKimim;

/// <summary>
/// One Ben Kimim game. "setup" (host picks the number of hands, the chat and who plays) → per hand "playing" →
/// "handOver" (every head shown until the host deals again) → … → "finished". Everything lives in memory; every call
/// happens under the room gate. A player's own head never reaches that player while they are still guessing, and a
/// guess's result reaches nobody before its suspense is over.
/// </summary>
/// <param name="hostId">The room's current host, read on every call (the host can change mid-game).</param>
/// <param name="players">Who is in the room right now, with their connection.</param>
/// <param name="remembered">Settings from this room's previous game of this kind, if any.</param>
/// <param name="remember">Saves the settings to the room when the game begins.</param>
/// <param name="order">Puts the players in turn order; defaults to a random shuffle.</param>
/// <param name="random">Gives 0..n−1, for the draw of boards and heads.</param>
public sealed class BenKimimSession(
    Func<Guid> hostId,
    Func<IReadOnlyList<BkPlayer>> players,
    TimeProvider time,
    BkSettings? remembered,
    Action<BkSettings> remember,
    Func<IReadOnlyList<Guid>, List<Guid>>? order = null,
    Func<int, int>? random = null) : IGameSession
{
    public const int MinPlayers = 2, MaxSeats = 8, MaxChat = 120, ChatKept = 50;
    public static readonly TimeSpan TurnTime = TimeSpan.FromSeconds(150);
    public static readonly TimeSpan SuspenseTime = TimeSpan.FromSeconds(3);
    public static readonly TimeSpan ChatGap = TimeSpan.FromSeconds(1);
    private const string HostOnly = "Bunu yalnızca oda sahibi yapabilir.";

    private readonly Func<int, int> _random = random ?? RandomNumberGenerator.GetInt32;
    private readonly Func<IReadOnlyList<Guid>, List<Guid>> _order = order ?? (ids => Shuffled(ids, RandomNumberGenerator.GetInt32));
    private BkSettings _settings = remembered ?? BkSettings.Default;

    // setup: who the host stood up, and who the host sat down (they keep their seat ahead of the rest)
    private readonly HashSet<Guid> _benched = [];
    private readonly List<Guid> _chosen = [];

    // the game
    private readonly List<Guid> _seats = [];
    private readonly Dictionary<Guid, UserDto> _profiles = [];
    private readonly Dictionary<Guid, int> _totals = [];

    // the hand
    private int _hand;
    private List<Guid> _handPlayers = [];
    private List<string> _board = [];
    private readonly Dictionary<Guid, string> _heads = [];
    private readonly Dictionary<Guid, string> _status = [];
    private readonly Dictionary<Guid, int> _questions = [];
    private readonly Dictionary<Guid, int> _handPoints = [];
    private readonly Dictionary<Guid, HashSet<string>> _down = [];
    private bool _someoneFound;

    // the turn
    private Guid? _turnUser;
    private int _turnNo;
    private DateTimeOffset _turnEnds;
    private (Guid User, string Avatar, DateTimeOffset RevealAt)? _guess;
    private BkResultView? _lastResult;
    private int _resultSeq;

    // chat
    private readonly List<BkChatView> _chat = [];
    private readonly Dictionary<Guid, DateTimeOffset> _lastChat = [];
    private int _chatSeq;

    /// <summary>A refused action can still change the table (time ran out, someone left); the next tick must broadcast that.</summary>
    private bool _unbroadcast;

    public string Stage { get; private set; } = "setup";
    public bool IsFinished => Stage == "finished";

    private DateTimeOffset Now => time.GetUtcNow();

    public async Task<string?> HandleAsync(Guid userId, string action, JsonElement payload)
    {
        await Task.CompletedTask;
        if (IsFinished) return "Oyun bitti.";
        if (!players().Any(p => p.User.Id == userId)) return "Odada değilsin.";
        var changed = Advance();
        if (IsFinished) return changed ? null : "Oyun bitti.";
        if (changed) _unbroadcast = true;
        return action switch
        {
            "settings" or "seat" or "begin" when Stage != "setup" => "Oyun başladı.",
            "settings" or "seat" or "begin" or "next" when userId != hostId() => HostOnly,
            "settings" => ChangeSettings(payload),
            "seat" => Seat(payload),
            "begin" => Begin(),
            "next" => Next(payload),
            "chat" => Chat(userId, payload),
            "skip" or "guess" or "flip" when Stage == "setup" => "Oyun başlamadı.",
            "skip" or "guess" or "flip" when !_seats.Contains(userId) => "Bu oyunda oynamıyorsun.",
            "skip" or "guess" or "flip" when Stage != "playing" || IntProp(payload, "hand") != _hand => "El bitti.",
            "flip" => Flip(userId, payload),
            "skip" or "guess" when _guess is not null => "Tahmin sürüyor.",
            "skip" or "guess" when IntProp(payload, "turn") != _turnNo => "Sıra geçti.",
            "skip" or "guess" when userId != _turnUser => "Sıra sende değil.",
            "skip" => Skip(),
            "guess" => Guess(userId, payload),
            _ => "Bilinmeyen işlem.",
        };
    }

    // ---------- setup ----------

    private List<BkPlayer> Connected => players().Where(p => p.Connected).ToList();

    /// <summary>
    /// Who plays, in room order: everyone connected whom the host has not stood up, at most eight; those the host sat
    /// down come first. So with eight or fewer everyone plays, and a freed seat fills by itself.
    /// </summary>
    private List<BkPlayer> Seated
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
        if (IntProp(p, "hands") is not { } hands || !BkSettings.HandOptions.Contains(hands)) return "Geçersiz ayar.";
        _settings = new BkSettings(hands, BoolProp(p, "chat") ?? _settings.Chat);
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
        if (connected.All(c => c.User.Id != user)) return "Odada değil.";
        if (_chosen.Contains(user)) return null;
        if (connected.Count(c => _chosen.Contains(c.User.Id)) >= MaxSeats) return "En fazla 8 oyuncu oynayabilir.";
        _benched.Remove(user);
        _chosen.Add(user);
        return null;
    }

    private string? Begin()
    {
        var seated = Seated;
        if (seated.Count < MinPlayers) return "En az 2 kişi gerekli.";
        foreach (var s in seated) _profiles[s.User.Id] = s.User;
        _seats.AddRange(_order(seated.Select(s => s.User.Id).ToList()));
        foreach (var id in _seats) _totals[id] = 0;
        remember(_settings);
        StartHand();
        return null;
    }

    // ---------- hands and turns ----------

    private void StartHand()
    {
        var present = players().Select(p => p.User.Id).ToHashSet();
        var handPlayers = _seats.Where(present.Contains).ToList();
        if (handPlayers.Count < MinPlayers)
        {
            Stage = "finished";
            return;
        }
        _hand++;
        _handPlayers = handPlayers;
        var (board, heads) = BenKimimAvatars.Draw(_handPlayers.Count, _random);
        _board = board;
        _heads.Clear();
        _status.Clear();
        _questions.Clear();
        _handPoints.Clear();
        _down.Clear();
        for (var i = 0; i < _handPlayers.Count; i++)
        {
            var id = _handPlayers[i];
            _heads[id] = heads[i];
            _status[id] = "playing";
            _questions[id] = 0;
            _handPoints[id] = 0;
            _down[id] = [];
        }
        _someoneFound = false;
        _guess = null;
        Stage = "playing";
        StartTurn(_handPlayers[(_hand - 1) % _handPlayers.Count]);
    }

    private void StartTurn(Guid user)
    {
        _turnUser = user;
        _questions[user]++;
        _turnNo++;
        _turnEnds = Now + TurnTime;
    }

    /// <summary>The turn goes to the next player still guessing after the one on turn; with nobody left the hand is over.</summary>
    private void NextTurn()
    {
        var from = _turnUser is { } u ? _handPlayers.IndexOf(u) : -1;
        for (var step = 1; step <= _handPlayers.Count; step++)
        {
            var id = _handPlayers[(from + step + _handPlayers.Count) % _handPlayers.Count];
            if (_status[id] == "playing")
            {
                StartTurn(id);
                return;
            }
        }
        _turnUser = null;
        Stage = "handOver";
    }

    private string? Skip()
    {
        NextTurn();
        return null;
    }

    private string? Guess(Guid userId, JsonElement p)
    {
        if (StrProp(p, "avatar") is not { } avatar || !_board.Contains(avatar)) return "Bu kişi tahtada yok.";
        _guess = (userId, avatar, Now + SuspenseTime);
        return null;
    }

    /// <summary>
    /// The suspense is over: score the guess, then the turn moves on. A guesser who left the room meanwhile gets the
    /// reveal but nothing for it: they are "left", like anyone who leaves.
    /// </summary>
    private void Resolve()
    {
        var (user, avatar, _) = _guess!.Value;
        _guess = null;
        var correct = _heads[user] == avatar;
        var points = 0;
        if (players().All(p => p.User.Id != user)) _status[user] = "left";
        else if (correct)
        {
            points = Math.Max(4, 10 - _questions[user]) + (_someoneFound ? 0 : 2);
            _someoneFound = true;
            _status[user] = "found";
        }
        else _status[user] = "out";
        _handPoints[user] = points;
        _totals[user] += points;
        _lastResult = new BkResultView(++_resultSeq, user, avatar, correct, points);
        NextTurn();
    }

    private string? Next(JsonElement p)
    {
        if (Stage != "handOver") return "El henüz bitmedi.";
        if (IntProp(p, "hand") != _hand) return null;
        if (_hand >= _settings.Hands) Stage = "finished";
        else StartHand();
        return null;
    }

    // ---------- the board and the chat ----------

    private string? Flip(Guid userId, JsonElement p)
    {
        if (StrProp(p, "avatar") is not { } avatar || !_board.Contains(avatar)) return "Bu kişi tahtada yok.";
        if (!_down.TryGetValue(userId, out var down)) return "Bu elde oynamıyorsun.";
        if (BoolProp(p, "down") ?? true) down.Add(avatar);
        else down.Remove(avatar);
        return null;
    }

    private string? Chat(Guid userId, JsonElement p)
    {
        if (!_settings.Chat) return "Sohbet kapalı.";
        var text = (StrProp(p, "text") ?? "").Trim();
        if (text.Length == 0) return "Bir şey yaz.";
        if (text.Length > MaxChat) return "En fazla 120 karakter.";
        if (_lastChat.TryGetValue(userId, out var last) && Now - last < ChatGap) return "Biraz bekle.";
        _lastChat[userId] = Now;
        _chat.Add(new BkChatView(++_chatSeq, userId, text));
        if (_chat.Count > ChatKept) _chat.RemoveAt(0);
        return null;
    }

    // ---------- time and people leaving ----------

    /// <summary>Applies whatever happened since the last call: people who left, a guess's reveal, a turn's time running out.</summary>
    private bool Advance() => SyncPlayers() | Expire();

    private bool Expire()
    {
        if (Stage != "playing") return false;
        if (_guess is { } g)
        {
            if (Now < g.RevealAt) return false;
            Resolve();
            return true;
        }
        if (Now < _turnEnds) return false;
        NextTurn();
        return true;
    }

    /// <summary>
    /// A player who left the room is out of this hand with nothing ("left"), and loses the turn if it was theirs. One
    /// whose guess is in suspense waits for its result. Fewer than two players left in the room ends the game.
    /// </summary>
    private bool SyncPlayers()
    {
        if (Stage is "setup" or "finished") return false;
        var present = players().Select(p => p.User.Id).ToHashSet();
        if (_seats.Count(present.Contains) < MinPlayers)
        {
            Stage = "finished";
            return true;
        }
        if (Stage != "playing") return false;
        var changed = false;
        foreach (var id in _handPlayers)
        {
            if (present.Contains(id) || _status[id] != "playing" || _guess?.User == id) continue;
            _status[id] = "left";
            _handPoints[id] = 0;
            changed = true;
        }
        if (changed && _turnUser is { } t && _status[t] != "playing" && _guess is null) NextTurn();
        return changed;
    }

    public bool Tick()
    {
        var changed = Advance() | _unbroadcast;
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
        var playing = Stage == "playing";
        var seated = setup ? Seated.Select(p => p.User.Id).ToList() : _seats;
        var candidates = setup ? Connected.OrderBy(p => seated.Contains(p.User.Id) ? 0 : 1).Select(p => p.User).ToList() : [];
        var seats = setup
            ? []
            : _handPlayers.Select(id => new BkSeat(
                _profiles[id],
                id == userId && playing && _status[id] == "playing" ? null : _heads[id],
                _status[id],
                _questions[id],
                _handPoints[id],
                _totals[id],
                connected.Contains(id))).ToList();
        return new BkView(
            Stage,
            userId == hostId(),
            seated.Contains(userId),
            _settings,
            candidates,
            [.. seated],
            _hand,
            setup ? [] : [.. _board],
            seats,
            playing ? _turnUser : null,
            _turnNo,
            playing && _guess is null ? Math.Max(0, (int)(_turnEnds - Now).TotalMilliseconds) : null,
            _down.TryGetValue(userId, out var down) ? [.. _board.Where(down.Contains)] : [],
            _guess is { } g ? new BkGuessView(g.User, g.Avatar, Math.Max(0, (int)(g.RevealAt - Now).TotalMilliseconds)) : null,
            _lastResult,
            _settings.Chat ? [.. _chat] : null);
    }

    // ---------- helpers ----------

    private static List<Guid> Shuffled(IReadOnlyList<Guid> ids, Func<int, int> random)
    {
        var list = ids.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = random(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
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
