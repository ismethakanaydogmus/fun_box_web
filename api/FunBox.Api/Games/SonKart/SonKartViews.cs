using FunBox.Api.Common;

namespace FunBox.Api.Games.SonKart;

public sealed record SonKartPlayer(UserDto User, bool Connected);

/// <param name="Target">Points to win; 0 means a single hand.</param>
/// <param name="Stacking">Whether a +2/+4 can be passed on with another.</param>
public sealed record SonKartSettings(int Target, bool Stacking)
{
    public static readonly SonKartSettings Default = new(300, true);
}

public sealed record SeatView(UserDto User, int Cards, int Total, bool Connected, bool LastCard);

/// <summary>The latest thing that happened at the table, for the screen to animate. <paramref name="Card"/> only for "play".</summary>
public sealed record Move(int Seq, Guid User, string Kind, Card? Card, int Count);

public sealed record RevealedHand(Guid User, List<Card> Cards, int Points);

public sealed record HandResult(Guid Winner, int Points, List<RevealedHand> Hands);

/// <param name="Hand">My own cards, sorted; empty for anyone not seated.</param>
/// <param name="Playable">Ids of my cards I may play right now.</param>
/// <param name="Under">Up to two cards under the top of the discard pile, nearest first.</param>
/// <param name="Penalty">Cards the player on turn owes (+2/+4, stacked).</param>
/// <param name="Drawn">The card I just drew and may still play.</param>
/// <param name="Catchable">Who forgot to call "Son kart!" and can still be caught.</param>
/// <param name="Candidates">In setup: everyone connected, seated first.</param>
public sealed record SonKartView(
    string Stage,
    bool IsHost,
    bool IsPlayer,
    SonKartSettings Settings,
    List<SeatView> Seats,
    List<Card> Hand,
    List<int> Playable,
    Card? Top,
    List<Card> Under,
    string? Color,
    int Direction,
    Guid? TurnUser,
    int HandNo,
    int Turn,
    int RemainingMs,
    int Penalty,
    int? Drawn,
    Guid? Catchable,
    int DrawPile,
    Move? LastMove,
    HandResult? Result,
    List<Guid> Winners,
    List<UserDto> Candidates);
