using FunBox.Api.Games.KarisikKelimeler;

namespace FunBox.Api.Tests;

public class KarisikRulesTests
{
    [Fact]
    public void Normalize_TurkishCaseAndSpaces()
    {
        Assert.Equal("kalem", KarisikRules.Normalize(" KALEM "));
        Assert.Equal("ışık", KarisikRules.Normalize("IŞIK"));
        Assert.Equal("incir", KarisikRules.Normalize("İNCİR"));
    }

    [Theory]
    [InlineData("kalem")]
    [InlineData("anne")]
    [InlineData("baba")]
    public void Scramble_IsAPermutation_NeverTheWord(string word)
    {
        var rng = new Random(7);
        for (var i = 0; i < 1000; i++)
        {
            var s = KarisikRules.Scramble(word, rng.Next);
            Assert.NotEqual(word, s);
            Assert.Equal(word.Order(), s.Order());
        }
    }

    [Fact]
    public void Scramble_WithAnUnluckyRandom_StillDiffers()
    {
        // A random that always says 0 makes Fisher–Yates rotate; one that keeps every letter in place must still be undone.
        Assert.NotEqual("kalem", KarisikRules.Scramble("kalem", n => n - 1));
    }

    [Fact]
    public void Points_DropByOneAfterHint()
    {
        Assert.Equal(5, KarisikRules.Points(5, hinted: false));
        Assert.Equal(4, KarisikRules.Points(5, hinted: true));
    }
}
