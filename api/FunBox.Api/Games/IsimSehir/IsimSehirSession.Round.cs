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
    /// <summary>Points each player gave their own valid answers this round: player → category → 10/5/0.</summary>
    private readonly Dictionary<Guid, Dictionary<string, int>> _points = [];
    private static readonly int[] PointOptions = [10, 5, 0];

    private void StartRound()
    {
        _round++;
        _letter = DrawLetter();
        _answers.Clear();
        _points.Clear();
        _finishedScoring.Clear();
        _final = false;
        _endsAt = Now + TimeSpan.FromSeconds(_settings.Seconds);
        Stage = "writing";
    }

    private string? HandleRound(Guid userId, string action, JsonElement payload)
    {
        if (Stage == "setup") return "Oyun henüz başlamadı.";
        // A late tap is judged against the clock, not against when the tick last ran. If that moves the stage on,
        // the tap itself is refused (and a refusal isn't broadcast), so the next tick must broadcast it.
        if (Advance()) _unbroadcast = true;
        return action switch
        {
            "answer" => Answer(userId, payload),
            "done" => Done(userId, payload),
            "score" => Score(userId, payload),
            "finishScoring" => FinishScoring(userId, payload),
            "next" => Next(userId),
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

    /// <summary>Checks who may score now; null means go ahead. A tap for an earlier round is dropped silently.</summary>
    private string? CanScore(Guid userId, JsonElement payload, out bool stale)
    {
        stale = false;
        if (Stage != "scoring") return "Şu an puanlama yok.";
        if (!_playing.Contains(userId)) return "Bu turda oynamıyorsun.";
        if (IntProp(payload, "round") != _round)
        {
            stale = true;
            return null;
        }
        return _finishedScoring.Contains(userId) ? "Puanlamanı bitirdin." : null;
    }

    private string? Score(Guid userId, JsonElement payload)
    {
        if (CanScore(userId, payload, out var stale) is { } error) return error;
        if (stale) return null;
        if (StrProp(payload, "category") is not { } category || !_settings.Categories.Contains(category) || !IsValid(userId, category))
            return "Bu cevap puanlanamaz.";
        if (IntProp(payload, "points") is not { } points || !PointOptions.Contains(points)) return "Puan 10, 5 ya da 0 olmalı.";
        (_points.TryGetValue(userId, out var mine) ? mine : _points[userId] = [])[category] = points;
        return null;
    }

    private string? FinishScoring(Guid userId, JsonElement payload)
    {
        if (CanScore(userId, payload, out var stale) is { } error) return error;
        if (stale) return null;
        var mine = _points.GetValueOrDefault(userId);
        if (_settings.Categories.Any(c => IsValid(userId, c) && mine?.ContainsKey(c) != true)) return "Önce tüm cevaplarını puanla.";
        _finishedScoring.Add(userId);
        CloseScoringIfDone();
        return null;
    }

    /// <summary>
    /// Scoring ends when every connected player has finished (a disconnected one isn't waited for) or its time is up;
    /// whatever wasn't scored counts 0. Returns true if the stage changed.
    /// </summary>
    private bool CloseScoringIfDone()
    {
        if (Stage != "scoring") return false;
        var connected = _players().Where(p => p.Connected).Select(p => p.User.Id).ToHashSet();
        if (Now < _endsAt && !_playing.Where(connected.Contains).All(_finishedScoring.Contains)) return false;
        Stage = "result";
        foreach (var id in _playing) _totals[id] += RoundPoints(id);
        return true;
    }

    private string? Next(Guid userId)
    {
        if (Stage != "result") return "Şu an sonraki tur yok.";
        if (userId != _hostId()) return HostOnly;
        if (_round >= _settings.Rounds) Stage = "finished";
        else StartRound();
        return null;
    }

    private bool IsValid(Guid userId, string category) =>
        _answers.GetValueOrDefault(userId)?.GetValueOrDefault(category) is { } text && IsimSehirRules.StartsWith(text, _letter!.Value);

    /// <summary>What the player has earned this round so far (unscored answers count 0).</summary>
    private int RoundPoints(Guid userId) =>
        Stage is "scoring" or "result" or "finished" ? _points.GetValueOrDefault(userId)?.Values.Sum() ?? 0 : 0;

    private List<CategoryBoard> Board() =>
        _settings.Categories.Select(category =>
        {
            var texts = _playing.ToDictionary(id => id, id => _answers.GetValueOrDefault(id)?.GetValueOrDefault(category));
            var counts = texts.Values.OfType<string>().GroupBy(IsimSehirRules.SameKey).ToDictionary(g => g.Key, g => g.Count());
            var rows = _playing.Select(id =>
            {
                var text = texts[id];
                var valid = IsValid(id, category);
                int? points = !valid ? 0
                    : _points.GetValueOrDefault(id)?.TryGetValue(category, out var given) == true ? given
                    : Stage == "scoring" ? null : 0;
                return new AnswerRow(id, text, valid, text is null ? 0 : counts[IsimSehirRules.SameKey(text)], points);
            }).ToList();
            return new CategoryBoard(category, rows);
        }).ToList();

    private List<Guid> Winners()
    {
        if (Stage != "finished") return [];
        var best = _playing.Max(id => _totals[id]);
        return _playing.Where(id => _totals[id] == best).ToList();
    }

    /// <summary>A stage change made while handling an action, not yet broadcast.</summary>
    private bool _unbroadcast;

    /// <summary>Moves the stage on if its time is up (or everyone finished scoring). Returns true if it changed.</summary>
    private bool Advance()
    {
        var locked = CloseIfTimeUp();
        return CloseScoringIfDone() || locked;
    }

    public bool Tick()
    {
        var changed = Advance() || _unbroadcast;
        _unbroadcast = false;
        return changed;
    }
}
