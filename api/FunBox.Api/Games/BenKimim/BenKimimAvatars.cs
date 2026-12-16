namespace FunBox.Api.Games.BenKimim;

/// <summary>The hand-written half of the catalog: board sizes and the balanced draw. <see cref="All"/> is generated.</summary>
public static partial class BenKimimAvatars
{
    public const int Attempts = 200;
    private static readonly string[] HairColors = ["siyah", "kahve", "sari", "kizil", "beyaz"];

    private static readonly Func<BkAvatar, bool>[] YesNo =
    [
        a => a.Gender == "k",
        a => a.Age == "yasli",
        a => a.Glasses,
        a => a.Hat,
        a => a.FacialHair,
        a => a.Earrings,
    ];

    // Built on first use: field initialisers across the two halves of this partial class run in file order, so
    // reading All here at type initialisation could still see it unset.
    private static Dictionary<string, BkAvatar>? _byId;
    private static Dictionary<string, BkAvatar> ById => _byId ??= All.ToDictionary(a => a.Id);

    /// <summary>24 for 2–3 players, 28 for 4–6, 32 for 7–8.</summary>
    public static int BoardSize(int players) => players <= 3 ? 24 : players <= 6 ? 28 : 32;

    public static BkAvatar? Find(string id) => ById.GetValueOrDefault(id);

    /// <summary>
    /// How many balance rules a board breaks: every yes/no trait must be on 30–70% of it, every hair colour on at least
    /// two. A board that breaks none makes every question worth asking.
    /// </summary>
    public static int Violations(IReadOnlyList<BkAvatar> board)
    {
        var n = board.Count;
        var broken = YesNo.Count(f =>
        {
            var c = board.Count(f);
            return c * 10 < n * 3 || c * 10 > n * 7;
        });
        return broken + HairColors.Count(h => board.Count(a => a.HairColor == h) < 2);
    }

    /// <summary>
    /// A board of <see cref="BoardSize"/> people in shuffled order, and one different head from it per player.
    /// Tries up to <see cref="Attempts"/> boards and keeps the first balanced one, else the least unbalanced: never stuck.
    /// </summary>
    /// <param name="random">Gives 0..n−1.</param>
    public static (List<string> Board, List<string> Heads) Draw(int players, Func<int, int> random)
    {
        var size = BoardSize(players);
        List<BkAvatar>? best = null;
        var bestScore = int.MaxValue;
        for (var i = 0; i < Attempts && bestScore > 0; i++)
        {
            var board = Shuffle([.. All], random).Take(size).ToList();
            var score = Violations(board);
            if (score < bestScore) (best, bestScore) = (board, score);
        }
        var ids = best!.Select(a => a.Id).ToList();
        var heads = Shuffle([.. ids], random).Take(players).ToList();
        return (ids, heads);
    }

    private static List<T> Shuffle<T>(List<T> list, Func<int, int> random)
    {
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = random(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }
}
