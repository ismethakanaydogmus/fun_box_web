using System.Security.Cryptography;
using System.Text.Json;
using FunBox.Api.Common;

namespace FunBox.Api.Games.KarisikKelimeler;

/// <summary>
/// One Karışık Kelimeler game. "setup" (host picks the word count) → per word "playing" (everyone sees the same scrambled
/// letters and guesses; the first right guess ends the round) → "roundOver" (the word and the feed stay until the host moves
/// on) → … → "finished". All calls happen under the room gate.
/// </summary>
/// <param name="hostId">The room's current host, read on every call (the host can change mid-game).</param>
/// <param name="players">Who is in the room right now, with their connection.</param>
/// <param name="remembered">Settings from this room's previous game of this kind, if any.</param>
/// <param name="remember">Saves the settings to the room when the game begins.</param>
/// <param name="random">Gives 0..n−1; defaults to <see cref="RandomNumberGenerator"/>.</param>
public sealed class KarisikSession(
    Func<Guid> hostId,
    Func<IReadOnlyList<KarisikPlayer>> players,
    IKarisikWordSource words,
    TimeProvider time,
    KarisikSettings? remembered,
    Action<KarisikSettings> remember,
    Func<int, int>? random = null) : IGameSession
{
    public const int MinPlayers = 2;
    public static readonly int[] WordOptions = [10, 15, 20, 30, 40, 50];
    private const string HostOnly = "Bunu yalnızca oda sahibi yapabilir.";
    private const string DrawFailed = "Kelime alınamadı, tekrar dene.";

    private readonly Func<int, int> _random = random ?? RandomNumberGenerator.GetInt32;
    private KarisikSettings _settings = remembered ?? KarisikSettings.Default;

    /// <summary>Who plays, fixed when the game begins, in join order.</summary>
    private readonly List<Guid> _playing = [];
    private readonly Dictionary<Guid, UserDto> _profiles = [];
    private readonly Dictionary<Guid, int> _totals = [];
    private readonly HashSet<int> _usedWords = [];
    /// <summary>The order the three length bands take turns in this game.</summary>
    private WordBand[] _bands = [WordBand.Short, WordBand.Medium, WordBand.Long];

    private int _round;
    private string? _word;
    private string? _scrambled;
    private DateTimeOffset _endsAt, _hintAt;
    private bool _hintSent;
    // Whether players could see the hint before this action: a guess that beats the hint's broadcast scores in full.
    private bool _hintShown;
    private readonly List<FeedRow> _feed = [];
    private int _feedIds;
    private Solved? _solved;
    private readonly Dictionary<Guid, DateTimeOffset> _lastGuess = [];

    /// <summary>A refused action can still change the stage (its time ran out); the next tick must broadcast that.</summary>
    private bool _unbroadcast;

    public string Stage { get; private set; } = "setup";
    public bool IsFinished => Stage == "finished";

    private DateTimeOffset Now => time.GetUtcNow();

    public async Task<string?> HandleAsync(Guid userId, string action, JsonElement payload)
    {
        if (IsFinished) return "Oyun bitti.";
        if (Player(userId) is not { } me) return "Odada değilsin.";
        _profiles[userId] = me.User;
        _hintShown = _hintSent;
        if (Advance()) _unbroadcast = true;
        return action switch
        {
            "settings" or "begin" when Stage != "setup" => "Oyun başladı.",
            "settings" or "begin" or "next" when userId != hostId() => HostOnly,
            "settings" => ChangeSettings(payload),
            "begin" => await Begin(),
            "guess" => Guess(userId, payload),
            "next" => await Next(payload),
            _ => "Bilinmeyen işlem.",
        };
    }

    private string? ChangeSettings(JsonElement p)
    {
        if (IntProp(p, "words") is not { } count || !WordOptions.Contains(count)) return "Kelime sayısı 10, 15, 20, 30, 40 ya da 50 olmalı.";
        _settings = new KarisikSettings(count);
        return null;
    }

    private async Task<string?> Begin()
    {
        var present = players().Where(p => p.Connected).ToList();
        if (present.Count < MinPlayers) return "En az 2 oyuncu gerekli.";
        var bands = Enum.GetValues<WordBand>();
        for (var i = bands.Length - 1; i > 0; i--)
        {
            var j = _random(i + 1);
            (bands[i], bands[j]) = (bands[j], bands[i]);
        }
        KarisikWordDto? first;
        try { first = await words.DrawAsync(present.Select(p => p.User.Id).ToList(), _usedWords, bands[0]); }
        catch (Exception) { return DrawFailed; }
        if (first is null) return "Kelime bulunamadı.";

        _bands = bands;
        foreach (var p in present)
        {
            _playing.Add(p.User.Id);
            _profiles[p.User.Id] = p.User;
            _totals[p.User.Id] = 0;
        }
        remember(_settings);
        StartRound(first);
        return null;
    }

    private void StartRound(KarisikWordDto word)
    {
        _usedWords.Add(word.Id);
        _round++;
        _word = word.Text;
        _scrambled = KarisikRules.Scramble(word.Text, _random);
        _endsAt = Now.AddSeconds(KarisikRules.RoundSeconds);
        _hintAt = _endsAt.AddSeconds(-KarisikRules.HintSecondsLeft);
        _hintSent = false;
        _feed.Clear();
        _feedIds = 0;
        _solved = null;
        _lastGuess.Clear();
        Stage = "playing";
    }

    private string? Guess(Guid userId, JsonElement p)
    {
        if (Stage == "setup") return "Oyun başlamadı.";
        if (!_playing.Contains(userId)) return "Bu turda oynamıyorsun.";
        // A guess for another word is refused, not ignored: an "ok" would make the hub resend the whole room.
        if (IntProp(p, "round") != _round || Stage != "playing") return "Tur bitti.";
        var text = StrProp(p, "text")?.Trim();
        if (string.IsNullOrEmpty(text)) return "Tahmin boş olamaz.";
        if (text.Length > KarisikRules.MaxGuessLength) return "Tahmin en fazla 20 karakter olabilir.";
        if (CooldownLeft(userId) > TimeSpan.Zero) return "Biraz bekle.";
        _lastGuess[userId] = Now;

        var correct = KarisikRules.Normalize(text) == _word;
        var points = correct ? KarisikRules.Points(_word!.Length, _hintShown) : 0;
        _feed.Add(new FeedRow(++_feedIds, userId, text, correct, points));
        if (_feed.Count > KarisikRules.MaxFeed) _feed.RemoveAt(0);
        if (correct)
        {
            _totals[userId] += points;
            _solved = new Solved(userId, points);
            Stage = "roundOver";
        }
        return null;
    }

    /// <summary>Moves on from the result of the round it names; a late repeat for an earlier round is ignored.</summary>
    private async Task<string?> Next(JsonElement p)
    {
        if (IntProp(p, "round") != _round) return null;
        if (Stage != "roundOver") return "Şu an sonraki kelime yok.";
        if (_round >= _settings.Words)
        {
            Stage = "finished";
            return null;
        }
        KarisikWordDto? word;
        try { word = await words.DrawAsync(_playing, _usedWords, _bands[_round % _bands.Length]); }
        catch (Exception) { return DrawFailed; }
        if (word is null) Stage = "finished";
        else StartRound(word);
        return null;
    }

    private bool Hinted => Now >= _hintAt;

    private TimeSpan CooldownLeft(Guid userId) =>
        _lastGuess.TryGetValue(userId, out var last) && last + KarisikRules.GuessCooldown > Now ? last + KarisikRules.GuessCooldown - Now : TimeSpan.Zero;

    /// <summary>Shows the hint when its time comes and ends the round when time is up. True if anyone's view changed.</summary>
    private bool Advance()
    {
        if (Stage != "playing") return false;
        if (Now >= _endsAt)
        {
            Stage = "roundOver";
            return true;
        }
        if (_hintSent || !Hinted) return false;
        _hintSent = true;
        return true;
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
        var inRound = Stage is "playing" or "roundOver";
        var playing = Stage == "playing";
        return new KarisikView(
            Stage,
            userId == hostId(),
            _playing.Contains(userId),
            _settings,
            _playing.Select(id => new KarisikPlayerView(_profiles[id], _totals[id], connected.Contains(id))).ToList(),
            _round,
            inRound ? _scrambled : null,
            inRound ? _word!.Length : 0,
            inRound && Hinted ? _word![..1] : null,
            Stage is "roundOver" or "finished" ? _word : null,
            playing ? (int)Math.Max(0, (_endsAt - Now).TotalMilliseconds) : 0,
            playing ? (int)CooldownLeft(userId).TotalMilliseconds : 0,
            inRound ? [.. _feed] : [],
            Stage == "roundOver" ? _solved : null,
            IsFinished ? Winners() : []);
    }

    private List<Guid> Winners()
    {
        if (_playing.Count == 0) return [];
        var best = _playing.Max(id => _totals[id]);
        return _playing.Where(id => _totals[id] == best).ToList();
    }

    public void OnPlayerConnectionChanged(Guid userId, bool connected) { }

    private KarisikPlayer? Player(Guid userId) => players().FirstOrDefault(p => p.User.Id == userId);

    private static int? IntProp(JsonElement p, string name) =>
        p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : null;

    private static string? StrProp(JsonElement p, string name) =>
        p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
