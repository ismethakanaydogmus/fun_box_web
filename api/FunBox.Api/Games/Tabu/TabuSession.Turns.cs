using System.Text.Json;
using FunBox.Api.Common;

namespace FunBox.Api.Games.Tabu;

// Turns: "ready" (next narrator presses ready) ⇄ "turn" (card + clock), until "finished".
public sealed partial class TabuSession
{
    public static readonly TimeSpan NarratorGrace = TimeSpan.FromSeconds(30);
    /// <summary>How long a card stays before the next correct/pass/taboo counts: stops scripted taps from draining the deck.</summary>
    public static readonly TimeSpan MinCardTime = TimeSpan.FromSeconds(1);
    private const string Mask = "✱✱✱✱✱";
    private static readonly CardView Masked = new(Mask, [Mask, Mask, Mask, Mask, Mask]);

    private readonly HashSet<int> _used = [];
    private int _teamTurn;              // whose turn is next (in "ready") or now (in "turn")
    private Guid _narrator;
    private TabuCardDto? _card;
    private int _seq, _passesLeft;
    private DateTimeOffset _endsAt;
    private DateTimeOffset _shownAt;
    private DateTimeOffset? _pausedAt;
    private DateTimeOffset? _unreachableSince; // "ready": when the waiting team last had nobody connected
    private TimeSpan _remainingAtPause;
    private List<string> _correct = [], _passed = [], _taboo = [];
    private TurnSummary? _last;
    private List<int> _winners = [];

    public int Round { get; private set; }

    private DateTimeOffset Now => _time.GetUtcNow();
    private bool InGame(Guid id) => _teams.Any(t => t.Members.Contains(id));
    private int TeamOf(Guid id) => _teams.FindIndex(t => t.Members.Contains(id));

    private void StartGame()
    {
        Stage = "ready";
        Round = 1;
        _teamTurn = 0;
    }

    private async Task<string?> HandleTurnAsync(Guid userId, string action, JsonElement payload)
    {
        if (action is not ("ready" or "correct" or "pass" or "taboo")) return "Bilinmeyen işlem.";
        if (Stage == "setup") return "Oyun henüz başlamadı.";
        if (action == "ready")
        {
            if (Stage != "ready") return "Anlatım zaten sürüyor.";
            if (NextNarrator(_teams[_teamTurn]) != userId) return "Sıra sende değil.";
            return await StartTurnAsync(userId);
        }

        if (Stage != "turn") return "Şu an anlatım yok.";
        if (action == "taboo")
        {
            if (!InGame(userId) || TeamOf(userId) == _teamTurn) return "Tabu'ya yalnızca rakip takım basabilir.";
        }
        else if (userId != _narrator) return "Bunu yalnızca anlatıcı yapabilir.";

        if (IntProp(payload, "seq") != _seq) return null; // a late tap for a card that is already gone
        if (_pausedAt is not null) return "Anlatıcı bağlantı bekliyor.";
        if (_pausedAt is null && Now >= _endsAt)
        {
            EndTurn();
            return null;
        }
        if (Now - _shownAt < MinCardTime) return null; // faster than a person can play: ignore

        if (action == "pass" && _passesLeft == 0) return "Pas hakkın bitti.";
        // Draw first: if the draw throws, nothing has been counted and the retry is still valid.
        var next = await DrawAsync();
        switch (action)
        {
            case "correct":
                _correct.Add(_card!.Word);
                _teams[_teamTurn].Score++;
                break;
            case "pass":
                _passesLeft--;
                _passed.Add(_card!.Word);
                break;
            default:
                _taboo.Add(_card!.Word);
                _teams[_teamTurn].Score--;
                break;
        }
        ShowCard(next);
        return null;
    }

    public void OnPlayerConnectionChanged(Guid userId, bool connected)
    {
        if (Stage != "turn" || userId != _narrator) return;
        if (!connected && _pausedAt is null)
        {
            _remainingAtPause = _endsAt > Now ? _endsAt - Now : TimeSpan.Zero;
            _pausedAt = Now;
        }
        else if (connected && _pausedAt is not null)
        {
            _endsAt = Now + _remainingAtPause;
            _pausedAt = null;
        }
    }

    public bool Tick()
    {
        if (Stage == "turn")
        {
            var over = _pausedAt is { } paused ? Now - paused >= NarratorGrace : Now >= _endsAt;
            if (over) EndTurn();
            return over;
        }
        // Nobody on the next team can narrate: after the same grace a narrator gets, their turn passes,
        // so a brief drop doesn't cost a turn and the game doesn't wait forever.
        if (Stage == "ready" && NextNarrator(_teams[_teamTurn]) is null && _teams.Any(t => NextNarrator(t) is not null))
        {
            _unreachableSince ??= Now;
            if (Now - _unreachableSince < NarratorGrace) return false;
            AdvanceTeam();
            return true;
        }
        _unreachableSince = null;
        return false;
    }

    /// <summary>The team's next narrator: from its cursor, the first member who is here and connected (wrapping around).</summary>
    private Guid? NextNarrator(Team team)
    {
        var connected = _players().Where(p => p.Connected).Select(p => p.User.Id).ToHashSet();
        for (var k = 0; k < team.Members.Count; k++)
        {
            var id = team.Members[(team.Cursor + k) % team.Members.Count];
            if (connected.Contains(id)) return id;
        }
        return null;
    }

    private async Task<string?> StartTurnAsync(Guid narrator)
    {
        var first = await DrawAsync(); // before any state changes, so a failed draw leaves "ready" intact
        var team = _teams[_teamTurn];
        team.Cursor = (team.Members.IndexOf(narrator) + 1) % team.Members.Count;
        _narrator = narrator;
        (_correct, _passed, _taboo) = ([], [], []);
        _passesLeft = _settings.Passes;
        _seq = 0;
        _pausedAt = null;
        _endsAt = Now + TimeSpan.FromSeconds(_settings.TurnSeconds);
        Stage = "turn";
        ShowCard(first);
        return null;
    }

    private Task<TabuCardDto?> DrawAsync()
    {
        var present = Present();
        var players = _teams.SelectMany(t => t.Members).Where(present.Contains).ToList();
        return _cards.DrawAsync(players, _used);
    }

    private void ShowCard(TabuCardDto? card)
    {
        if (card is null)
        {
            _card = null;
            EndTurn();
            Finish();
            return;
        }
        _card = card;
        _shownAt = Now;
        _used.Add(card.Id);
        _seq++;
    }

    private void EndTurn()
    {
        _last = new TurnSummary(Profile(_narrator), _teamTurn, _correct, _passed, _taboo, _card?.Word, _correct.Count - _taboo.Count);
        _card = null;
        _pausedAt = null;
        AdvanceTeam();
    }

    private void AdvanceTeam()
    {
        Stage = "ready";
        _unreachableSince = null;
        if (++_teamTurn < _teams.Count) return;
        _teamTurn = 0;
        var done = _settings.Goal == "score" ? _teams.Any(t => t.Score >= _settings.Target) : Round >= _settings.Target;
        if (done) Finish();
        else Round++;
    }

    private void Finish()
    {
        if (IsFinished) return;
        var top = _teams.Max(t => t.Score);
        _winners = [.. Enumerable.Range(0, _teams.Count).Where(i => _teams[i].Score == top)];
        Stage = "finished";
    }

    private TurnView? TurnViewFor(Guid userId)
    {
        if (Stage != "turn" || _card is null) return null;
        var role = userId == _narrator ? "narrator"
            : !InGame(userId) ? "spectator"
            : TeamOf(userId) == _teamTurn ? "teammate" : "opponent";
        var card = role switch
        {
            "narrator" or "opponent" => new CardView(_card.Word, [.. _card.Forbidden]),
            "teammate" => Masked,
            _ => null,
        };
        var remaining = _pausedAt is null ? (_endsAt > Now ? _endsAt - Now : TimeSpan.Zero) : _remainingAtPause;
        return new TurnView(Profile(_narrator), _teamTurn, role, card, _seq, (int)remaining.TotalMilliseconds, _pausedAt is not null,
            _passesLeft, _correct.Count, _passed.Count, _taboo.Count);
    }

    private ReadyView? ReadyViewFor(Guid userId)
    {
        if (Stage != "ready") return null;
        var team = _teams[_teamTurn];
        var next = NextNarrator(team) ?? team.Members.ElementAtOrDefault(team.Cursor);
        return new ReadyView(Profile(next), _teamTurn, next == userId, InGame(userId) ? _last : null);
    }

    private FinishedView? FinishedViewFor(Guid userId) =>
        IsFinished ? new FinishedView(_winners, InGame(userId) ? _last : null) : null;
}
