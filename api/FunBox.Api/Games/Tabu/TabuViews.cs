using FunBox.Api.Common;

namespace FunBox.Api.Games.Tabu;

/// <summary>A player in the room right now, as the session sees them.</summary>
public sealed record TabuPlayer(UserDto User, bool Connected);

/// <param name="Goal">"score": first to <paramref name="Target"/> points (checked at the end of a round); "rounds": <paramref name="Target"/> rounds.</param>
public sealed record TabuSettings(int TurnSeconds, int Passes, string Goal, int Target);
public sealed record TabuTeam(string Name, string Color, List<Guid> Members);

/// <summary>What Tabu keeps in the room between games: teams and settings.</summary>
public sealed record TabuMemory(List<TabuTeam> Teams, TabuSettings Settings);

/// <summary>Everything one player may see. Stage: "setup" | "ready" | "turn" | "finished".</summary>
public sealed record TabuView(
    string Stage, bool IsHost, List<TeamView> Teams, List<UserDto> Unassigned, TabuSettings Settings, int Round,
    TurnView? Turn, ReadyView? Ready, FinishedView? Finished);

public sealed record TeamView(string Name, string Color, List<UserDto> Players, int Score);

/// <summary>The card as this player may see it. The narrator's teammates only ever get the fixed mask.</summary>
public sealed record CardView(string Word, List<string> Forbidden);

/// <param name="Role">"narrator" | "opponent" | "teammate" | "spectator" (spectators get no card).</param>
/// <param name="Seq">Which card of the turn this is; actions carry it so a late tap never hits the next card.</param>
public sealed record TurnView(
    UserDto Narrator, int Team, string Role, CardView? Card, int Seq, int RemainingMs, bool Paused,
    int PassesLeft, int Correct, int Passed, int Taboo);

/// <param name="TimedOut">The card on screen when time ran out: shown to everyone, worth no points.</param>
public sealed record TurnSummary(
    UserDto Narrator, int Team, List<string> Correct, List<string> Passed, List<string> Taboo, string? TimedOut, int Points);

/// <param name="Last">The turn that just ended; null for spectators, who never see cards.</param>
public sealed record ReadyView(UserDto Narrator, int Team, bool IsMe, TurnSummary? Last);

/// <param name="Winners">Team indexes with the top score; more than one is a draw.</param>
public sealed record FinishedView(List<int> Winners, TurnSummary? Last);
