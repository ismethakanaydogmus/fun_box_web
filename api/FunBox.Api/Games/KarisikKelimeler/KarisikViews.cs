using FunBox.Api.Common;

namespace FunBox.Api.Games.KarisikKelimeler;

public sealed record KarisikPlayer(UserDto User, bool Connected);

public sealed record KarisikSettings(int Words)
{
    public static readonly KarisikSettings Default = new(10);
}

/// <summary>
/// What one person sees. <see cref="Word"/> is sent only once the round is over; <see cref="Hint"/> (the first letter) only once
/// 20 seconds are left.
/// </summary>
public sealed record KarisikView(
    string Stage,
    bool IsHost,
    bool IsPlayer,
    KarisikSettings Settings,
    List<KarisikPlayerView> Players,
    int Round,
    string? Scrambled,
    int Length,
    string? Hint,
    string? Word,
    int RemainingMs,
    int CooldownMs,
    List<FeedRow> Feed,
    Solved? Solved,
    List<Guid> Winners);

public sealed record KarisikPlayerView(UserDto User, int Total, bool Connected);

/// <summary>One guess in the round's feed; <see cref="Id"/> counts up within the round.</summary>
public sealed record FeedRow(int Id, Guid User, string Text, bool Correct, int Points);

/// <summary>Who guessed the round's word first, and the points it gave.</summary>
public sealed record Solved(Guid User, int Points);
