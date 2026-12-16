namespace FunBox.Api.Games.BenKimim;

/// <summary>The hand-written half of the catalog: board sizes and the balanced draw. <see cref="All"/> is generated.</summary>
public static partial class BenKimimAvatars
{
    public const int Attempts = 400;

    private static readonly Func<BkAvatar, bool>[] YesNo =
    [
        a => a.Gender == "k",
        a => a.Glasses,
        a => a.Hat,
        a => a.Earrings,
        a => a.Scarf,
        a => a.Stripes,
        a => a.Tie,
    ];

    // Built on first use: field initialisers across the two halves of this partial class run in file order, so
    // reading All here at type initialisation could still see it unset.
    private static Dictionary<string, BkAvatar>? _byId;
    private static Dictionary<string, BkAvatar> ById => _byId ??= All.ToDictionary(a => a.Id);

    /// <summary>24 for 2–3 players, 28 for 4–6, 32 for 7–8.</summary>
    public static int BoardSize(int players) => players <= 3 ? 24 : players <= 6 ? 28 : 32;

    public static BkAvatar? Find(string id) => ById.GetValueOrDefault(id);

    /// <summary>
    /// How many balance rules a board breaks: every yes/no trait on 40–60% of it, facial hair on 40–60% of its men, at
    /// least three hair colours, three hair styles and all four shirt colours. A board that breaks none makes every
    /// question worth asking.
    /// </summary>
    public static int Violations(IReadOnlyList<BkAvatar> board)
    {
        static bool OffHalf(int c, int n) => c * 10 < n * 4 || c * 10 > n * 6;
        var n = board.Count;
        var broken = YesNo.Count(f => OffHalf(board.Count(f), n));
        var men = board.Count(a => a.Gender == "e");
        if (OffHalf(board.Count(a => a.HasFacialHair), men)) broken++;
        if (board.Select(a => a.HairColor).Distinct().Count() < 3) broken++;
        if (board.Select(a => a.Hair).Distinct().Count() < 3) broken++;
        if (board.Select(a => a.Shirt).Distinct().Count() < 4) broken++;
        return broken;
    }

    /// <summary>
    /// A board of <see cref="BoardSize"/> people in shuffled order, and one different head from it per player.
    /// Starts from a random board, then for up to <see cref="Attempts"/> steps swaps one person on it for one off it,
    /// keeping any swap that breaks no more rules; stops once none is broken. Never stuck: it always returns a board.
    /// </summary>
    /// <param name="random">Gives 0..n−1.</param>
    public static (List<string> Board, List<string> Heads) Draw(int players, Func<int, int> random)
    {
        var size = BoardSize(players);
        var pool = Shuffle([.. All], random);
        var board = pool.Take(size).ToList();
        var rest = pool.Skip(size).ToList();
        var score = Violations(board);
        for (var i = 0; i < Attempts && score > 0; i++)
        {
            var on = random(board.Count);
            var off = random(rest.Count);
            (board[on], rest[off]) = (rest[off], board[on]);
            var next = Violations(board);
            if (next <= score) score = next;
            else (board[on], rest[off]) = (rest[off], board[on]);
        }
        var ids = Shuffle(board, random).Select(a => a.Id).ToList();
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
