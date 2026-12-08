using FunBox.Api.Common;

namespace FunBox.Api.Games.Tombala;

/// <summary>What one player sees. Other players' card contents never appear here, only how many cards they hold.</summary>
public sealed record TombalaView(
    string Stage, bool IsHost, List<TombalaCard> MyCards, List<CardCount> Counts, int MaxCards, TombalaDrawState? Drawing);

public sealed record CardCount(UserDto User, int Cards);

public sealed record TombalaDrawState(
    List<int> Drawn,
    bool Participant,
    List<MarkedCard> MyCards,
    List<int> Claimable,
    List<Winner> Winners,
    int DrawCooldownMs,
    int DrawBlockedMs,
    bool TombalaWon);

public sealed record MarkedCard(int[][] Rows, List<int> Marked);

/// <param name="Stage">1 = 1. Çinko, 2 = 2. Çinko, 3 = Tombala.</param>
public sealed record Winner(int Stage, UserDto User, int CardIndex, MarkedCard Card);
