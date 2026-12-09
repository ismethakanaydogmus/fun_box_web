using System.Globalization;
using System.Text.Json;
using FunBox.Api.Games.Tabu;

namespace FunBox.Api.Tests;

/// <summary>Quality rules for the Tabu card file itself (no database).</summary>
public class TabuCardPoolTests
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly string[] Categories = ["ev", "yemek", "meslek", "yer", "doga", "spor", "ulasim", "kavram", "okul-is", "eglence", "deyim"];

    private static readonly List<TabuCardSeed> Cards = JsonSerializer.Deserialize<List<TabuCardSeed>>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "taboo-cards.tr.json")), JsonSerializerOptions.Web)!;

    private static string Low(string s) => s.ToLower(Tr);
    private static string[] Parts(string s) => Low(s).Split(' ', StringSplitOptions.RemoveEmptyEntries);

    [Fact]
    public void EveryCard_HasWordCategoryAndFiveDistinctForbidden() => Assert.All(Cards, c =>
    {
        Assert.False(string.IsNullOrWhiteSpace(c.Word));
        Assert.Equal(5, c.Forbidden.Length);
        Assert.Equal(5, c.Forbidden.Select(Low).Distinct().Count());
        Assert.All(c.Forbidden, f => Assert.False(string.IsNullOrWhiteSpace(f)));
    });

    [Fact]
    public void Words_AreUnique_IgnoringTurkishCase()
    {
        var dupes = Cards.GroupBy(c => Low(c.Word)).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        Assert.Empty(dupes);
    }

    [Fact]
    public void Categories_AreFromTheFixedList() => Assert.All(Cards, c => Assert.Contains(c.Category, Categories));

    [Fact]
    public void NoForbiddenWord_SharesTheMainWordsRoot()
    {
        var bad = Cards.SelectMany(c =>
            from root in Parts(c.Word).Where(p => p.Length >= 3).Select(p => p[..3])
            from f in c.Forbidden
            where Parts(f).Any(p => p.StartsWith(root, StringComparison.Ordinal))
            select $"{c.Word} → {f}").ToList();
        Assert.Empty(bad);
    }

    [Fact]
    public void NoText_HasLeadingOrTrailingSpaces() => Assert.All(Cards, c =>
    {
        Assert.Equal(c.Word.Trim(), c.Word);
        Assert.All(c.Forbidden, f => Assert.Equal(f.Trim(), f));
    });

    [Fact]
    public void Pool_HasAtLeast1900Cards() => Assert.True(Cards.Count >= 1900, $"{Cards.Count} kart var");

    [Fact]
    public void EveryCategory_HasAFairShare() => Assert.All(Categories, cat =>
        Assert.True(Cards.Count(c => c.Category == cat) >= 100, $"{cat}: {Cards.Count(c => c.Category == cat)}"));
}
