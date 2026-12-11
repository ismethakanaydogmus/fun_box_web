using System.Text.RegularExpressions;
using FunBox.Api.Common;

namespace FunBox.Api.Games.CizGecir;

public sealed record CizPlayer(UserDto User, bool Connected);

/// <param name="Pace">hizli | normal | yavas | suresiz</param>
/// <param name="Length">tam (one step per player) | kisa (about half)</param>
public sealed record CizSettings(string Pace, string Length)
{
    public static readonly CizSettings Default = new("normal", "tam");
}

/// <summary>One step of an album: a sentence or a drawing (by id; the drawing itself is fetched with GameAsset).</summary>
/// <param name="Kind">text | drawing</param>
/// <param name="Empty">Nothing was written or drawn in time.</param>
/// <param name="Suggested">An empty first sentence was filled in from the idea pool.</param>
public sealed record EntryView(Guid Author, string Kind, string? Text, string? DrawingId, bool Empty, bool Suggested);

/// <summary>What this player has to do in the current step.</summary>
/// <param name="Kind">write | draw | describe</param>
/// <param name="Prompt">The latest non-empty step of the album that came to you (null when writing the first sentence).</param>
/// <param name="Redo">The prompt is of the step's own kind (a drawing to draw again, a sentence to rewrite) because a step was empty.</param>
/// <param name="PromptSkipped">The step right before yours was left empty.</param>
/// <param name="Submitted">You pressed "Bitti" and have not reopened it.</param>
/// <param name="Text">Your last submitted sentence in this step.</param>
/// <param name="DrawingId">Your last submitted drawing in this step.</param>
/// <param name="Idea">The idea "Fikir ver" gave you (first step only).</param>
public sealed record MyTask(string Kind, EntryView? Prompt, bool Redo, bool PromptSkipped, bool Submitted, string? Text, string? DrawingId, string? Idea);

/// <summary>The album being shown: its first <see cref="Revealed"/> steps.</summary>
public sealed record ShowView(int Album, int Albums, Guid Owner, int Revealed, int Total, List<EntryView> Entries);

public sealed record AlbumView(Guid Owner, List<EntryView> Entries);

/// <param name="Stage">setup | playing | album | finished</param>
/// <param name="Players">The players in play order (empty in setup).</param>
/// <param name="Candidates">In setup: everyone connected, who would play if the game began now.</param>
/// <param name="Kind">The current step's kind while playing.</param>
/// <param name="RemainingMs">Time left in the step; 0 during the grace period; null when untimed or not playing.</param>
/// <param name="Done">Players who pressed "Bitti" in this step.</param>
public sealed record CizView(
    string GameId,
    string Stage,
    bool IsHost,
    bool IsPlayer,
    CizSettings Settings,
    List<UserDto> Players,
    List<UserDto> Candidates,
    int Step,
    int Steps,
    string? Kind,
    int? RemainingMs,
    MyTask? Task,
    List<Guid> Done,
    ShowView? Show,
    List<AlbumView>? Albums);

public static partial class CizGecirText
{
    public const int MaxLength = 80;

    /// <summary>Trims and folds every run of whitespace into one space.</summary>
    public static string Clean(string s) => Spaces().Replace(s, " ").Trim();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
