using System.Globalization;
using System.Text;
using System.Text.Json;
using FunBox.Api.Games.KimDahaMuhtemel;

namespace FunBox.Api.Tests;

/// <summary>Quality rules for the Kim Daha Muhtemel question file itself (no database).</summary>
public class MuhtemelQuestionPoolTests
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly string[] Categories =
        ["arkadaslik", "seyahat", "okul-is", "para", "yemek", "teknoloji", "ask", "ev-aliskanlik", "gelecek", "sakarlik", "macera", "eglence"];

    private static readonly string[] Banned =
        ["kilo", "şişman", "çirkin", "namaz", "oruç", "ibadet", "kürt", "ermeni", "kanser", "depresyon", "seks", "alkol", "rakı", "bira", "sarhoş", "içki", "uyuşturucu", "esrar", "diyet"];

    private static readonly List<MuhtemelQuestionSeed> Questions = JsonSerializer.Deserialize<List<MuhtemelQuestionSeed>>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "kim-daha-muhtemel.tr.json")), JsonSerializerOptions.Web)!;

    private static string[] Words(string text)
    {
        var sb = new StringBuilder();
        foreach (var ch in text.ToLower(Tr)) sb.Append(char.IsLetterOrDigit(ch) ? ch : ' ');
        return sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    private static string Key(string text) => string.Join(' ', Words(text));

    [Fact]
    public void Pool_HasAtLeast1000Questions() => Assert.True(Questions.Count >= 1000, $"{Questions.Count} soru var");

    [Fact]
    public void EveryQuestion_StartsWithKim_EndsWithQuestionMark_AtMost90Chars()
    {
        var bad = Questions.Where(q => !q.Text.StartsWith("Kim ", StringComparison.Ordinal) || !q.Text.EndsWith('?')
            || q.Text.Length > 90 || q.Text != q.Text.Trim() || q.Text.Contains("  ")).Select(q => q.Text).ToList();
        Assert.Empty(bad);
    }

    [Fact]
    public void Categories_AreKnown_AndEachHasAtLeast60()
    {
        Assert.All(Questions, q => Assert.Contains(q.Category, Categories));
        Assert.All(Categories, c => Assert.True(Questions.Count(q => q.Category == c) >= 60, $"{c}: {Questions.Count(q => q.Category == c)}"));
    }

    [Fact]
    public void Texts_AreUnique_IgnoringTurkishCaseAndPunctuation()
    {
        var dupes = Questions.GroupBy(q => Key(q.Text)).Where(g => g.Count() > 1).Select(g => g.First().Text).ToList();
        Assert.Empty(dupes);
    }

    [Fact]
    public void NoNearDuplicates()
    {
        var sets = Questions.Select(q => (q.Text, Set: Words(q.Text).Where(w => w != "kim" && w.Length >= 3).ToHashSet())).ToList();
        var pairs = new List<string>();
        for (var i = 0; i < sets.Count; i++)
            for (var j = i + 1; j < sets.Count; j++)
            {
                var a = sets[i].Set; var b = sets[j].Set;
                if (a.Count == 0 || b.Count == 0) continue;
                var inter = a.Count(b.Contains);
                if ((double)inter / (a.Count + b.Count - inter) >= 0.8) pairs.Add($"{sets[i].Text} | {sets[j].Text}");
            }
        Assert.Empty(pairs);
    }

    [Fact]
    public void NoBannedTopics()
    {
        var bad = Questions.Where(q => Words(q.Text).Any(w => Banned.Any(b => w.StartsWith(b, StringComparison.Ordinal))))
            .Select(q => q.Text).ToList();
        Assert.Empty(bad);
    }

    [Fact]
    public void NoTemplateOveruse()
    {
        var heavy = Questions.GroupBy(q => string.Join(' ', Words(q.Text).Take(2))).Where(g => g.Count() > 40)
            .Select(g => $"{g.Key}: {g.Count()}").ToList();
        Assert.Empty(heavy);
    }
}
