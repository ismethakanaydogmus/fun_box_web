using System.Text.Json;
using FunBox.Api.Common;

namespace FunBox.Api.Games.KimDahaMuhtemel;

/// <summary>
/// One Kim Daha Muhtemel game. "setup" (host picks question count and voting time) → per question "voting" (everyone
/// secretly picks one player) → "result" (votes revealed, points given) → … → "finished". All calls happen under the room gate.
/// </summary>
/// <param name="hostId">The room's current host, read on every call (the host can change mid-game).</param>
/// <param name="players">Who is in the room right now, with their connection.</param>
/// <param name="remembered">Settings from this room's previous game of this kind, if any.</param>
/// <param name="remember">Saves the settings to the room when the game begins.</param>
public sealed class MuhtemelSession(
    Func<Guid> hostId,
    Func<IReadOnlyList<MuhtemelPlayer>> players,
    IMuhtemelQuestionSource questions,
    TimeProvider time,
    MuhtemelSettings? remembered,
    Action<MuhtemelSettings> remember) : IGameSession
{
    public const int MinPlayers = 3;
    public static readonly int[] QuestionOptions = [10, 15, 20];
    public static readonly int[] SecondOptions = [10, 15, 20];
    private const string HostOnly = "Bunu yalnızca oda sahibi yapabilir.";
    private const string DrawFailed = "Soru alınamadı, tekrar dene.";

    private MuhtemelSettings _settings = remembered ?? MuhtemelSettings.Default;

    /// <summary>Who plays, fixed when the game begins, in join order.</summary>
    private readonly List<Guid> _playing = [];
    private readonly Dictionary<Guid, UserDto> _profiles = [];
    private readonly Dictionary<Guid, int> _totals = [];
    private readonly Dictionary<Guid, int> _received = [];
    private readonly HashSet<int> _usedQuestions = [];

    private int _round;
    private string? _question;
    private DateTimeOffset _endsAt;
    private readonly Dictionary<Guid, Guid> _votes = [];
    private MuhtemelRoundResult? _result;
    private Dictionary<Guid, int> _roundPoints = [];

    /// <summary>A refused action can still close the voting (its time ran out); the next tick must broadcast that.</summary>
    private bool _unbroadcast;

    public string Stage { get; private set; } = "setup";
    public bool IsFinished => Stage == "finished";

    private DateTimeOffset Now => time.GetUtcNow();

    public async Task<string?> HandleAsync(Guid userId, string action, JsonElement payload)
    {
        if (IsFinished) return "Oyun bitti.";
        if (Player(userId) is not { } me) return "Odada değilsin.";
        _profiles[userId] = me.User;
        if (Advance()) _unbroadcast = true;
        return action switch
        {
            "settings" or "begin" when Stage != "setup" => "Oyun başladı.",
            "settings" or "begin" or "next" when userId != hostId() => HostOnly,
            "settings" => ChangeSettings(payload),
            "begin" => await Begin(),
            "vote" => Vote(userId, payload),
            "next" => await Next(),
            _ => "Bilinmeyen işlem.",
        };
    }

    private string? ChangeSettings(JsonElement p)
    {
        if (IntProp(p, "questions") is not { } count || !QuestionOptions.Contains(count)) return "Soru sayısı 10, 15 ya da 20 olmalı.";
        if (IntProp(p, "seconds") is not { } seconds || !SecondOptions.Contains(seconds)) return "Süre 10, 15 ya da 20 sn olmalı.";
        _settings = new MuhtemelSettings(count, seconds);
        return null;
    }

    private async Task<string?> Begin()
    {
        var present = players().Where(p => p.Connected).ToList();
        if (present.Count < MinPlayers) return "En az 3 oyuncu gerekli.";
        MuhtemelQuestionDto? first;
        try { first = await questions.DrawAsync(present.Select(p => p.User.Id).ToList(), _usedQuestions); }
        catch (Exception) { return DrawFailed; }

        foreach (var p in present)
        {
            _playing.Add(p.User.Id);
            _profiles[p.User.Id] = p.User;
            _totals[p.User.Id] = 0;
            _received[p.User.Id] = 0;
        }
        remember(_settings);
        if (first is null) Stage = "finished";
        else StartRound(first);
        return null;
    }

    private void StartRound(MuhtemelQuestionDto question)
    {
        _usedQuestions.Add(question.Id);
        _round++;
        _question = question.Text;
        _votes.Clear();
        _result = null;
        _roundPoints = [];
        _endsAt = Now.AddSeconds(_settings.Seconds);
        Stage = "voting";
    }

    private string? Vote(Guid userId, JsonElement p)
    {
        if (Stage == "setup") return "Oyun başlamadı.";
        if (!_playing.Contains(userId)) return "Bu turda oynamıyorsun.";
        if (IntProp(p, "round") != _round) return null;
        if (Stage != "voting") return "Süre doldu.";
        if (GuidProp(p, "target") is not { } target || !_playing.Contains(target)) return "Oyuncu bulunamadı.";
        _votes[userId] = target;
        CloseIfAllVoted();
        return null;
    }

    private async Task<string?> Next()
    {
        if (Stage != "result") return "Şu an sonraki soru yok.";
        if (_round >= _settings.Questions)
        {
            Stage = "finished";
            return null;
        }
        MuhtemelQuestionDto? question;
        try { question = await questions.DrawAsync(_playing, _usedQuestions); }
        catch (Exception) { return DrawFailed; }
        if (question is null) Stage = "finished";
        else StartRound(question);
        return null;
    }

    /// <summary>Closes the voting when its time is up or every connected player has voted. True if it closed.</summary>
    private bool Advance()
    {
        if (Stage != "voting") return false;
        if (Now >= _endsAt) { Close(); return true; }
        return CloseIfAllVoted();
    }

    private bool CloseIfAllVoted()
    {
        var connected = players().Where(p => p.Connected).Select(p => p.User.Id).ToHashSet();
        var waiting = _playing.Where(connected.Contains).ToList();
        if (waiting.Count == 0 || !waiting.All(_votes.ContainsKey)) return false;
        Close();
        return true;
    }

    private void Close()
    {
        Stage = "result";
        _result = Score();
    }

    /// <summary>Counts the votes and gives points (filled in by the scoring rules).</summary>
    private MuhtemelRoundResult Score()
    {
        var rows = _playing.Select(id => new VoteRow(id, _votes.TryGetValue(id, out var t) ? t : null, 0)).ToList();
        return new MuhtemelRoundResult([], [], rows);
    }

    public bool Tick()
    {
        var changed = Advance() || _unbroadcast;
        _unbroadcast = false;
        return changed;
    }

    public object? ViewFor(Guid userId)
    {
        var connected = players().Where(p => p.Connected).Select(p => p.User.Id).ToHashSet();
        var finished = Stage == "finished";
        return new MuhtemelView(
            Stage,
            userId == hostId(),
            _playing.Contains(userId),
            _settings,
            _playing.Select(id => new MuhtemelPlayerView(_profiles[id], _totals[id], _roundPoints.GetValueOrDefault(id), connected.Contains(id))).ToList(),
            _round,
            _question,
            Stage == "voting" ? (int)Math.Max(0, (_endsAt - Now).TotalMilliseconds) : 0,
            Stage == "voting" && _votes.TryGetValue(userId, out var mine) ? mine : null,
            Stage == "voting" ? _playing.Where(_votes.ContainsKey).ToList() : [],
            Stage is "result" or "finished" ? _result : null,
            finished ? Winners() : [],
            finished ? MostLikelyList() : []);
    }

    private List<Guid> Winners() => [];

    private List<MostLikely> MostLikelyList() => [];

    public void OnPlayerConnectionChanged(Guid userId, bool connected) { }

    private MuhtemelPlayer? Player(Guid userId) => players().FirstOrDefault(p => p.User.Id == userId);

    private static int? IntProp(JsonElement p, string name) =>
        p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : null;

    private static Guid? GuidProp(JsonElement p, string name) =>
        p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && Guid.TryParse(v.GetString(), out var g) ? g : null;
}
