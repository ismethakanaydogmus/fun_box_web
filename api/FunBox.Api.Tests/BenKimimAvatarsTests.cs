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
    [InlineData(2), InlineData(3), InlineData(4), InlineData(5), InlineData(6), InlineData(7), InlineData(8)]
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
    public void Draw_IsFast()
    {
        var random = new Random(1);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (var i = 0; i < 1000; i++) BenKimimAvatars.Draw(8, random.Next);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2), $"1000 draws took {watch.Elapsed}");
    }

    [Fact]
    public void Catalog_EveryPairDiffersInFour()
    {
        static int Distance(BkAvatar a, BkAvatar b) =>
            new[]
            {
                a.Gender != b.Gender, a.HairColor != b.HairColor, a.Hair != b.Hair, a.Glasses != b.Glasses, a.Hat != b.Hat,
                a.Earrings != b.Earrings, a.HasFacialHair != b.HasFacialHair, a.Shirt != b.Shirt, a.Scarf != b.Scarf,
                a.Stripes != b.Stripes, a.Tie != b.Tie,
            }.Count(d => d);
        var all = BenKimimAvatars.All;
        for (var i = 0; i < all.Length; i++)
            for (var j = i + 1; j < all.Length; j++)
                Assert.True(Distance(all[i], all[j]) >= 4, $"{all[i].Name} / {all[j].Name}");
    }

    [Fact]
    public void Violations_CountsBrokenRules()
    {
        var glasses = BenKimimAvatars.All.Where(a => a.Glasses).Take(24).ToList();
        Assert.True(BenKimimAvatars.Violations(glasses) > 0);

        // Every man has facial hair: gender and facial hair both break.
        var bearded = BenKimimAvatars.All.Where(a => a.HasFacialHair).ToList();
        Assert.True(BenKimimAvatars.Violations(bearded) >= 2);

        // Only two shirt colours on the board breaks the shirt rule.
        var twoShirts = BenKimimAvatars.All.Where(a => a.Shirt is "kirmizi" or "mavi").Take(24).ToList();
        var fourShirts = BenKimimAvatars.All.Take(24).ToList();
        Assert.True(BenKimimAvatars.Violations(twoShirts) > 0);
        Assert.True(BenKimimAvatars.Violations(twoShirts) >= BenKimimAvatars.Violations(fourShirts));
    }
}
