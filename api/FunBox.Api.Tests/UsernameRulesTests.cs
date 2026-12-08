using FunBox.Api.Auth;

namespace FunBox.Api.Tests;

public class UsernameRulesTests
{
    [Theory]
    [InlineData("ali", true)]
    [InlineData("al", false)]
    [InlineData("aaaaaaaaaaaaaaaaaaaaa", false)] // 21
    [InlineData("şükrü_99", true)]
    [InlineData("ali veli", false)]
    [InlineData("ali-veli", false)]
    [InlineData("", false)]
    [InlineData("ilker\n", false)]
    public void IsValid(string name, bool expected) => Assert.Equal(expected, UsernameRules.IsValid(name));

    [Fact]
    public void Normalize_DottedCapitalI_MatchesLowercase() =>
        Assert.Equal(UsernameRules.Normalize("ilker"), UsernameRules.Normalize("İlker"));

    [Fact]
    public void Normalize_DotlessCapitalI_BecomesDotlessLower() =>
        Assert.Equal("ılker", UsernameRules.Normalize("ILKER"));
}
