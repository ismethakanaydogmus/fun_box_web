using FunBox.Api.Games.BenKimim;

namespace FunBox.Api.Tests;

public class BenKimimAvatarsTests
{
    [Theory]
    [InlineData(2, 24), InlineData(3, 24), InlineData(4, 28), InlineData(6, 28), InlineData(7, 32), InlineData(8, 32)]
    public void BoardSize_ByPlayers(int players, int size) => Assert.Equal(size, BenKimimAvatars.BoardSize(players));

    [Fact]
    public void Draw_BoardFromCatalog_HeadsDistinctOnBoard()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var (board, heads) = BenKimimAvatars.Draw(8, new Random(seed).Next);
            Assert.Equal(32, board.Count);
            Assert.Equal(32, board.Distinct().Count());
            Assert.All(board, id => Assert.NotNull(BenKimimAvatars.Find(id)));
            Assert.Equal(8, heads.Count);
            Assert.Equal(8, heads.Distinct().Count());
            Assert.All(heads, id => Assert.Contains(id, board));
        }
    }

    [Theory]
    [InlineData(2), InlineData(5), InlineData(8)]
    public void Draw_IsBalanced(int players)
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var (board, _) = BenKimimAvatars.Draw(players, new Random(seed).Next);
            Assert.Equal(0, BenKimimAvatars.Violations(board.Select(id => BenKimimAvatars.Find(id)!).ToList()));
        }
    }

    [Fact]
    public void Draw_NeverStuck()
    {
        var (board, heads) = BenKimimAvatars.Draw(8, _ => 0);
        Assert.Equal(32, board.Distinct().Count());
        Assert.Equal(8, heads.Distinct().Count());
    }

    [Fact]
    public void Violations_CountsBrokenRules()
    {
        var glasses = BenKimimAvatars.All.Where(a => a.Glasses).Take(24).ToList();
        Assert.True(BenKimimAvatars.Violations(glasses) > 0);
    }
}
