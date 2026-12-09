using System.Text.Json;

namespace FunBox.Api.Games.IsimSehir;

public sealed partial class IsimSehirSession
{
    private int _round;
    private char? _letter;
    private DateTimeOffset _endsAt;
    private bool _final;
    /// <summary>This round's answers: player → category → cleaned text.</summary>
    private readonly Dictionary<Guid, Dictionary<string, string>> _answers = [];
    private readonly HashSet<Guid> _finishedScoring = [];

    private void StartRound()
    {
        _round++;
        _letter = DrawLetter();
        _answers.Clear();
        _finishedScoring.Clear();
        _final = false;
        _endsAt = Now + TimeSpan.FromSeconds(_settings.Seconds);
        Stage = "writing";
    }

    private string? HandleRound(Guid userId, string action, JsonElement payload)
    {
        if (Stage == "setup") return "Oyun henüz başlamadı.";
        CloseIfTimeUp(); // a late tap is judged against the clock, not against when the tick last ran
        return action switch
        {
            "answer" => Answer(userId, payload),
            "done" => Done(userId, payload),
            _ => "Bilinmeyen işlem.",
        };
    }

    /// <summary>Checks who may write now; null means go ahead. A tap for an earlier round is dropped silently.</summary>
    private string? CanWrite(Guid userId, JsonElement payload, out bool stale)
    {
        stale = false;
        if (!_playing.Contains(userId)) return "Bu turda oynamıyorsun.";
        if (IntProp(payload, "round") != _round)
        {
            stale = true;
            return null;
        }
        return Stage == "writing" ? null : "Süre doldu.";
    }

    private string? Answer(Guid userId, JsonElement payload)
    {
        if (CanWrite(userId, payload, out var stale) is { } error) return error;
        if (stale) return null;
        if (StrProp(payload, "category") is not { } category || !_settings.Categories.Contains(category)) return "Kategori bulunamadı.";
        var text = IsimSehirRules.Clean(StrProp(payload, "text"));
        if (text?.Length > MaxAnswerLength) return $"Cevap en fazla {MaxAnswerLength} karakter olabilir.";

        var mine = _answers.TryGetValue(userId, out var m) ? m : _answers[userId] = [];
        if (text is null) mine.Remove(category);
        else mine[category] = text;
        return null;
    }

    /// <summary>"Bitti!": everyone gets <see cref="FinalSeconds"/> more at most; a second "Bitti!" changes nothing.</summary>
    private string? Done(Guid userId, JsonElement payload)
    {
        if (CanWrite(userId, payload, out var stale) is { } error) return error;
        if (stale) return null;
        var mine = _answers.GetValueOrDefault(userId);
        if (!_settings.Categories.All(c => mine?.GetValueOrDefault(c) is { } text && IsimSehirRules.StartsWith(text, _letter!.Value)))
            return "Önce tüm kategorileri harfe uygun doldur.";
        _final = true;
        var last = Now + TimeSpan.FromSeconds(FinalSeconds);
        if (last < _endsAt) _endsAt = last;
        return null;
    }

    /// <summary>Locks the writing when its time is up. Returns true if the stage changed.</summary>
    private bool CloseIfTimeUp()
    {
        if (Stage != "writing" || Now < _endsAt) return false;
        Stage = "scoring";
        _final = false;
        _endsAt = Now + TimeSpan.FromSeconds(ScoringSeconds);
        return true;
    }

    private int RemainingMs() =>
        Stage is "writing" or "scoring" && _endsAt > Now ? (int)(_endsAt - Now).TotalMilliseconds : 0;

    private int RoundPoints(Guid userId) => 0;

    private List<CategoryBoard> Board() => [];

    private List<Guid> Winners() => [];

    public bool Tick() => CloseIfTimeUp();
}
