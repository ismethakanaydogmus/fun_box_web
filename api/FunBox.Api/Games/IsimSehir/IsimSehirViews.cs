using FunBox.Api.Common;

namespace FunBox.Api.Games.IsimSehir;

public sealed record IsimSehirPlayer(UserDto User, bool Connected);

/// <summary>Chosen by the host in setup; kept in the room for the next game.</summary>
public sealed record IsimSehirSettings(List<string> Categories, int Rounds, int Seconds, List<string> HardLetters)
{
    public static IsimSehirSettings Default => new(["isim", "sehir", "ulke", "hayvan", "bitki", "esya"], 5, 90, []);
}

/// <param name="Stage">setup | writing | scoring | result | finished</param>
/// <param name="IsPlayer">False for someone who came after the game began: they watch.</param>
/// <param name="RemainingMs">Writing or scoring time left; 0 otherwise.</param>
/// <param name="Final">Someone said "Bitti!": the last countdown is running.</param>
/// <param name="Mine">This player's own answers this round, by category. Never anyone else's while writing.</param>
/// <param name="Filled">How many categories each player has filled while writing.</param>
/// <param name="Board">Everyone's answers; only once the round is locked.</param>
/// <param name="Finished">Players who finished scoring this round.</param>
/// <param name="Winners">Set when the game is finished; more than one on a tie.</param>
public sealed record IsimSehirView(
    string Stage, bool IsHost, bool IsPlayer, IsimSehirSettings Settings, List<PlayerView> Players,
    int Round, char? Letter, int RemainingMs, bool Final, Dictionary<string, string> Mine, Dictionary<Guid, int> Filled,
    List<CategoryBoard>? Board, List<Guid> Finished, List<Guid> Winners);

public sealed record PlayerView(UserDto User, int Total, int RoundPoints, bool Connected);

public sealed record CategoryBoard(string Category, List<AnswerRow> Rows);

/// <param name="Valid">Not empty and starts with the round's letter; invalid answers score 0 and can't be scored.</param>
/// <param name="Same">How many players wrote this same word in this category (1 = only this player).</param>
/// <param name="Points">What the player gave themself; null until they do.</param>
public sealed record AnswerRow(Guid User, string? Text, bool Valid, int Same, int? Points);
