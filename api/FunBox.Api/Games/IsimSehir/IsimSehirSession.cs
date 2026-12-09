using System.Security.Cryptography;
using System.Text.Json;
using FunBox.Api.Common;

namespace FunBox.Api.Games.IsimSehir;

/// <summary>
/// One İsim Şehir game. "setup" (host picks categories, rounds, time) → per round "writing" (everyone fills in
/// words for the letter) → "scoring" (answers revealed, each player scores their own) → "result" → … → "finished".
/// All calls happen under the room gate.
/// </summary>
/// <param name="hostId">The room's current host, read on every call (the host can change mid-game).</param>
/// <param name="players">Who is in the room right now, with their connection.</param>
/// <param name="remembered">Settings from this room's previous İsim Şehir game, if any.</param>
/// <param name="remember">Saves the settings to the room when the game begins.</param>
public sealed partial class IsimSehirSession : IGameSession
{
    public const int MinPlayers = 2, MaxAnswerLength = 30, FinalSeconds = 10, ScoringSeconds = 60;
    public static readonly int[] RoundOptions = [5, 10];
    public static readonly int[] SecondOptions = [60, 90, 120];
    private const string HostOnly = "Bunu yalnızca oda sahibi yapabilir.";

    private readonly Func<Guid> _hostId;
    private readonly Func<IReadOnlyList<IsimSehirPlayer>> _players;
    private readonly TimeProvider _time;
    private readonly Action<IsimSehirSettings> _remember;
    private IsimSehirSettings _settings;

    /// <summary>Who plays, fixed when the game begins, in join order.</summary>
    private readonly List<Guid> _playing = [];
    private readonly Dictionary<Guid, UserDto> _profiles = [];
    private readonly Dictionary<Guid, int> _totals = [];

    public IsimSehirSession(Func<Guid> hostId, Func<IReadOnlyList<IsimSehirPlayer>> players, TimeProvider time,
        IsimSehirSettings? remembered, Action<IsimSehirSettings> remember)
    {
        (_hostId, _players, _time, _remember) = (hostId, players, time, remember);
        _settings = remembered ?? IsimSehirSettings.Default;
    }

    public string Stage { get; private set; } = "setup";
    public bool IsFinished => Stage == "finished";

    /// <summary>Letters drawn so far in this game, in order.</summary>
    public List<char> LettersUsed { get; } = [];

    private DateTimeOffset Now => _time.GetUtcNow();

    public Task<string?> HandleAsync(Guid userId, string action, JsonElement payload)
    {
        if (IsFinished) return Task.FromResult<string?>("Oyun bitti.");
        if (Player(userId) is not { } me) return Task.FromResult<string?>("Odada değilsin.");
        _profiles[userId] = me.User;
        return Task.FromResult(action switch
        {
            "settings" or "begin" when Stage != "setup" => "Oyun başladı.",
            "settings" or "begin" when userId != _hostId() => HostOnly,
            "settings" => ChangeSettings(payload),
            "begin" => Begin(),
            _ => HandleRound(userId, action, payload),
        });
    }

    private string? ChangeSettings(JsonElement p)
    {
        var categories = StrListProp(p, "categories");
        if (categories is null || categories.Any(c => !IsimSehirRules.Categories.Contains(c))) return "Bilinmeyen kategori.";
        var ordered = IsimSehirRules.Categories.Where(categories.Contains).ToList();
        if (ordered.Count < 3) return "En az 3 kategori seç.";
        if (IntProp(p, "rounds") is not { } rounds || !RoundOptions.Contains(rounds)) return "Tur sayısı 5 ya da 10 olmalı.";
        if (IntProp(p, "seconds") is not { } seconds || !SecondOptions.Contains(seconds)) return "Süre 60, 90 ya da 120 sn olmalı.";
        var hard = StrListProp(p, "hardLetters") ?? [];
        if (hard.Any(h => !IsimSehirRules.HardLetters.Contains(h))) return "Bu harf seçilemez.";
        _settings = new IsimSehirSettings(ordered, rounds, seconds, IsimSehirRules.HardLetters.Where(hard.Contains).ToList());
        return null;
    }

    private string? Begin()
    {
        var present = _players().Where(p => p.Connected).ToList();
        if (present.Count < MinPlayers) return "En az 2 oyuncu gerekli.";
        foreach (var p in present)
        {
            _playing.Add(p.User.Id);
            _profiles[p.User.Id] = p.User;
            _totals[p.User.Id] = 0;
        }
        _remember(_settings);
        StartRound();
        return null;
    }

    /// <summary>A random letter from the pool that hasn't come up in this game.</summary>
    private char DrawLetter()
    {
        var pool = IsimSehirRules.Letters
            .Where(c => !LettersUsed.Contains(c))
            .Where(c => !IsimSehirRules.HardLetters.Contains(c.ToString()) || _settings.HardLetters.Contains(c.ToString()))
            .ToList();
        var letter = pool[RandomNumberGenerator.GetInt32(pool.Count)];
        LettersUsed.Add(letter);
        return letter;
    }

    public object? ViewFor(Guid userId)
    {
        var connected = _players().Where(p => p.Connected).Select(p => p.User.Id).ToHashSet();
        return new IsimSehirView(
            Stage,
            userId == _hostId(),
            _playing.Contains(userId),
            _settings,
            _playing.Select(id => new PlayerView(_profiles[id], _totals[id], RoundPoints(id), connected.Contains(id))).ToList(),
            _round,
            _letter,
            RemainingMs(),
            _final,
            Stage == "writing" && _answers.TryGetValue(userId, out var mine) ? new(mine) : [],
            Stage == "writing" ? _playing.ToDictionary(id => id, id => _answers.GetValueOrDefault(id)?.Count ?? 0) : [],
            Stage is "scoring" or "result" or "finished" ? Board() : null,
            [.. _finishedScoring],
            Winners());
    }

    public void OnPlayerConnectionChanged(Guid userId, bool connected) { }

    private IsimSehirPlayer? Player(Guid userId) => _players().FirstOrDefault(p => p.User.Id == userId);

    private static int? IntProp(JsonElement p, string name) =>
        p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : null;

    private static string? StrProp(JsonElement p, string name) =>
        p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static List<string>? StrListProp(JsonElement p, string name)
    {
        if (p.ValueKind != JsonValueKind.Object || !p.TryGetProperty(name, out var v) || v.ValueKind != JsonValueKind.Array) return null;
        var list = new List<string>();
        foreach (var e in v.EnumerateArray())
        {
            if (e.ValueKind != JsonValueKind.String) return null;
            list.Add(e.GetString()!);
        }
        return list;
    }
}
