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

    private string? HandleRound(Guid userId, string action, JsonElement payload) => "Bilinmeyen işlem.";

    private int RemainingMs() =>
        Stage is "writing" or "scoring" && _endsAt > Now ? (int)(_endsAt - Now).TotalMilliseconds : 0;

    private int RoundPoints(Guid userId) => 0;

    private List<CategoryBoard> Board() => [];

    private List<Guid> Winners() => [];
}
