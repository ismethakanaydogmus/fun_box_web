using FunBox.Api.Games.Tombala;

namespace FunBox.Api.Tests;

public class TombalaCardTests
{
    private static readonly List<TombalaCard> Cards = Enumerable.Range(0, 2000).Select(_ => TombalaCards.Generate()).ToList();

    private static (int lo, int hi) Range(int col) => col == 0 ? (1, 9) : col == 8 ? (80, 90) : (col * 10, col * 10 + 9);

    [Fact]
    public void Generate_HasThreeRowsOfFiveInNineColumns()
    {
        foreach (var c in Cards)
        {
            Assert.Equal(3, c.Rows.Length);
            Assert.All(c.Rows, row =>
            {
                Assert.Equal(9, row.Length);
                Assert.Equal(5, row.Count(n => n != 0));
            });
            Assert.Equal(15, c.Numbers.Distinct().Count());
            Assert.All(Enumerable.Range(0, 3), r => Assert.Equal(5, c.RowNumbers(r).Length));
        }
    }

    [Fact]
    public void Generate_NumbersFitColumnRanges_AndAscendDownColumns()
    {
        foreach (var c in Cards)
            for (var col = 0; col < 9; col++)
            {
                var (lo, hi) = Range(col);
                var column = c.Rows.Select(r => r[col]).Where(n => n != 0).ToList();
                Assert.All(column, n => Assert.InRange(n, lo, hi));
                Assert.Equal(column.Order(), column);
                Assert.Equal(column.Distinct().Count(), column.Count);
            }
    }

    [Fact]
    public void Generate_EveryColumnHasOneToThreeNumbers()
    {
        foreach (var c in Cards)
            for (var col = 0; col < 9; col++)
                Assert.InRange(c.Rows.Count(r => r[col] != 0), 1, 3);
    }

    [Fact]
    public void GenerateUnique_NeverRepeatsATakenCard()
    {
        var taken = new HashSet<string>();
        var keys = Enumerable.Range(0, 500).Select(_ => TombalaCards.GenerateUnique(taken).Key).ToList();

        Assert.Equal(500, keys.Distinct().Count());
        Assert.Equal(500, taken.Count);
    }
}
