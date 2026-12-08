using System.Security.Cryptography;
using System.Text.Json.Serialization;

namespace FunBox.Api.Games.Tombala;

/// <summary>A Turkish tombala card: 3 rows × 9 columns, 5 numbers per row, 0 = empty cell.</summary>
public sealed record TombalaCard(int[][] Rows)
{
    [JsonIgnore] public IEnumerable<int> Numbers => Rows.SelectMany(r => r).Where(n => n != 0);

    public int[] RowNumbers(int row) => Rows[row].Where(n => n != 0).ToArray();

    /// <summary>Identity of the card's numbers, for "no two identical cards in a game".</summary>
    [JsonIgnore] public string Key => string.Join(",", Numbers.Order());
}

public static class TombalaCards
{
    private const int Columns = 9, RowCount = 3, PerRow = 5;

    private static (int lo, int hi) ColumnRange(int col) => col == 0 ? (1, 9) : col == 8 ? (80, 90) : (col * 10, col * 10 + 9);

    public static TombalaCard GenerateUnique(ISet<string> takenKeys)
    {
        while (true)
        {
            var card = Generate();
            if (takenKeys.Add(card.Key)) return card;
        }
    }

    public static TombalaCard Generate()
    {
        var counts = ColumnCounts();
        var filled = RowLayout(counts);
        var rows = Enumerable.Range(0, RowCount).Select(_ => new int[Columns]).ToArray();
        for (var col = 0; col < Columns; col++)
        {
            var (lo, hi) = ColumnRange(col);
            var pool = Enumerable.Range(lo, hi - lo + 1).ToArray();
            RandomNumberGenerator.Shuffle<int>(pool);
            var numbers = pool.Take(counts[col]).Order().ToArray();
            var i = 0;
            for (var r = 0; r < RowCount; r++)
                if (filled[r, col]) rows[r][col] = numbers[i++];
        }
        return new TombalaCard(rows);
    }

    /// <summary>Every column gets 1 number; the remaining 6 go to random columns, at most 3 per column.</summary>
    private static int[] ColumnCounts()
    {
        var counts = Enumerable.Repeat(1, Columns).ToArray();
        for (var extra = RowCount * PerRow - Columns; extra > 0;)
        {
            var col = RandomNumberGenerator.GetInt32(Columns);
            if (counts[col] == RowCount) continue;
            counts[col]++;
            extra--;
        }
        return counts;
    }

    /// <summary>Picks which rows each column fills so that every row ends up with exactly 5 numbers.</summary>
    private static bool[,] RowLayout(int[] counts)
    {
        while (true)
        {
            var filled = new bool[RowCount, Columns];
            var perRow = new int[RowCount];
            for (var col = 0; col < Columns; col++)
            {
                var rows = new[] { 0, 1, 2 };
                RandomNumberGenerator.Shuffle<int>(rows);
                foreach (var r in rows.Take(counts[col]))
                {
                    filled[r, col] = true;
                    perRow[r]++;
                }
            }
            if (perRow.All(n => n == PerRow)) return filled;
        }
    }
}
