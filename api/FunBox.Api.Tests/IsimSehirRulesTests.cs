using FunBox.Api.Games.IsimSehir;

namespace FunBox.Api.Tests;

public class IsimSehirRulesTests
{
    [Theory]
    [InlineData("  ali   veli ", "ali veli")]
    [InlineData("Güzel", "Güzel")]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void Clean_TrimsCollapsesAndNormalizes(string? input, string? expected) => Assert.Equal(expected, IsimSehirRules.Clean(input));

    [Theory]
    [InlineData("istanbul", 'İ', true)]
    [InlineData("İzmir", 'İ', true)]
    [InlineData("Izmir", 'İ', false)]
    [InlineData("ılgaz", 'I', true)]
    [InlineData("çorum", 'C', false)]
    [InlineData("Çorum", 'Ç', true)]
    [InlineData("kars", 'K', true)]
    public void StartsWith_UsesTurkishLetters(string text, char letter, bool expected) =>
        Assert.Equal(expected, IsimSehirRules.StartsWith(text, letter));

    [Fact]
    public void SameKey_IgnoresTurkishCaseAndSpacing() =>
        Assert.Equal(IsimSehirRules.SameKey("İstanbul"), IsimSehirRules.SameKey(IsimSehirRules.Clean("istanbul  ")!));

    [Fact]
    public void Letters_HaveNoSoftG() => Assert.DoesNotContain('Ğ', IsimSehirRules.Letters);
}
