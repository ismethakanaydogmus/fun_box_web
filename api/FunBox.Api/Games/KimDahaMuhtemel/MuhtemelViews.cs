using FunBox.Api.Common;

namespace FunBox.Api.Games.KimDahaMuhtemel;

public sealed record MuhtemelPlayer(UserDto User, bool Connected);

public sealed record MuhtemelSettings(int Questions, int Seconds)
{
    public static MuhtemelSettings Default => new(10, 10);
}

/// <summary>
/// What one user sees. Whom others voted for is never sent while voting: only <see cref="MyVote"/> and who has voted.
/// <see cref="Result"/> is filled in "result" and "finished"; <see cref="Winners"/> and <see cref="MostLikely"/> only in "finished".
/// </summary>
public sealed record MuhtemelView(
    string Stage,
    bool IsHost,
    bool IsPlayer,
    MuhtemelSettings Settings,
    List<MuhtemelPlayerView> Players,
    int Round,
    string? Question,
    int RemainingMs,
    Guid? MyVote,
    List<Guid> Voted,
    MuhtemelRoundResult? Result,
    List<Guid> Winners,
    List<MostLikely> MostLikely);

public sealed record MuhtemelPlayerView(UserDto User, int Total, int RoundPoints, bool Connected);

/// <param name="Tally">Votes from others only (a vote for yourself never counts), most first; only people with at least one.</param>
/// <param name="Top">Everyone tied for the most votes from others; empty if nobody got one.</param>
/// <param name="Votes">One row per player: Target == Voter is a vote for yourself, null is no vote.</param>
public sealed record MuhtemelRoundResult(List<Tally> Tally, List<Guid> Top, List<VoteRow> Votes);

public sealed record Tally(Guid User, int Votes);

public sealed record VoteRow(Guid Voter, Guid? Target, int Points);

public sealed record MostLikely(Guid User, int Votes);
