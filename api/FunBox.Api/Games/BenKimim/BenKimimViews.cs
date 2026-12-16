using FunBox.Api.Common;

namespace FunBox.Api.Games.BenKimim;

public sealed record BkPlayer(UserDto User, bool Connected);

/// <param name="Hands">How many hands the game lasts: 3, 5, 7, 9, 11 or 13.</param>
/// <param name="Chat">Whether the in-game chat is on.</param>
public sealed record BkSettings(int Hands, bool Chat)
{
    public static readonly BkSettings Default = new(5, true);
    public static readonly int[] HandOptions = [3, 5, 7, 9, 11, 13];
}

/// <param name="Avatar">Who is on this player's head. Null for the viewer's own head while they are still guessing.</param>
/// <param name="Status">playing, found, out (a wrong guess) or left (left the room this hand).</param>
/// <param name="Questions">How many turns this player has had this hand.</param>
public sealed record BkSeat(UserDto User, string? Avatar, string Status, int Questions, int HandPoints, int Total, bool Connected);

/// <summary>A guess in its moment of suspense: the result is not known to anyone yet.</summary>
public sealed record BkGuessView(Guid User, string Avatar, int RemainingMs);

/// <summary>The last guess, once revealed. <paramref name="Seq"/> grows with every guess, for the screen to react once.</summary>
public sealed record BkResultView(int Seq, Guid User, string Avatar, bool Correct, int Points);

public sealed record BkChatView(int Id, Guid User, string Text);

/// <param name="Candidates">Setup only: everyone connected, seated first.</param>
/// <param name="Seated">Who plays: in setup who would sit, afterwards the game's players.</param>
/// <param name="Seats">This hand's players in turn order.</param>
/// <param name="RemainingMs">Time left on the turn; null outside a turn and during a guess's suspense.</param>
/// <param name="Down">The viewer's own lowered people on this hand's board.</param>
/// <param name="Chat">The last 50 messages; null when the chat is off.</param>
public sealed record BkView(
    string Stage,
    bool IsHost,
    bool IsPlayer,
    BkSettings Settings,
    List<UserDto> Candidates,
    List<Guid> Seated,
    int Hand,
    List<string> Board,
    List<BkSeat> Seats,
    Guid? TurnUser,
    int Turn,
    int? RemainingMs,
    List<string> Down,
    BkGuessView? Guess,
    BkResultView? LastResult,
    List<BkChatView>? Chat);
