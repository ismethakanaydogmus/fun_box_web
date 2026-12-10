using System.Text.Json;
using System.Text.RegularExpressions;

namespace FunBox.Api.Tests;

/// <summary>Quality rules for the Karışık Kelimeler word file itself (no database).</summary>
public class KarisikWordPoolTests
{
    private static readonly string[] Banned =
        ["bok", "sik", "göt", "orospu", "piç", "kahpe", "namaz", "oruç", "kürt", "ermeni", "kanser", "seks", "alkol", "rakı", "bira", "şarap", "viski", "votka", "sarhoş", "esrar", "eroin", "kokain", "uyuşturucu", "silah", "tabanca", "intihar", "ölü"];

    /// <summary>Real words that only look like they start with a banned root.</summary>
    private static readonly HashSet<string> Allowed =
        ["boks", "boksör", "sikke", "ölüm", "ölümlü", "ölümsüz"];

    private static readonly List<string> Words = JsonSerializer.Deserialize<List<string>>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "karisik-kelimeler.tr.json")))!;

    private static int Band(string w) => w.Length <= 5 ? 0 : w.Length <= 7 ? 1 : 2;

    [Fact]
    public void Pool_HasAtLeast2200Words() => Assert.True(Words.Count >= 2200, $"{Words.Count} kelime");

    [Fact]
    public void EveryWord_Is4To9AllowedLetters()
    {
        var ok = new Regex("^[abcçdefgğhıijklmnoöprsştuüvyz]{4,9}$");
        Assert.Empty(Words.Where(w => !ok.IsMatch(w)).ToList());
    }

    [Fact]
    public void Words_AreUnique() => Assert.Empty(Words.GroupBy(w => w).Where(g => g.Count() > 1).Select(g => g.Key));

    [Fact]
    public void EachBand_HasAtLeast500()
    {
        var counts = Enumerable.Range(0, 3).Select(b => Words.Count(w => Band(w) == b)).ToArray();
        Assert.All(counts, c => Assert.True(c >= 500, $"bantlar: {string.Join(", ", counts)}"));
    }

    [Fact]
    public void NoTwoWords_AreAnagrams()
    {
        var clashes = Words.GroupBy(w => new string(w.Order().ToArray())).Where(g => g.Count() > 1)
            .Select(g => string.Join("/", g));
        Assert.Empty(clashes);
    }

    [Fact]
    public void NoBannedWords() =>
        Assert.Empty(Words.Where(w => !Allowed.Contains(w) && Banned.Any(w.StartsWith)).ToList());

    // "-ca/-ce" mostly makes adverbs ("güzelce", "dostça"); only these are nouns or adjectives in their own right.
    static readonly HashSet<string> CeNouns =
    [
        "aldatmaca", "bahçe", "başlıca", "bilmece", "bulmaca", "bütçe", "cüce", "derece", "dilekçe", "düşünce",
        "eğlence", "fırça", "gece", "güvence", "karınca", "kelepçe", "koskoca", "kraliçe", "pençe", "sakınca",
    ];

    // Inflected forms, adverbs and other non-nouns found in review.
    static readonly string[] NotBaseForms =
    [
        "dünden", "yürekten", "yalandan", "bilinen", "beslenen", "resmen", "kısmen", "günaydın", "birbiri",
        "ayakta", "ileride", "görünürde", "görünüşte", "meydanda", "gitgide", "önceleri", "kuşlar", "doğacak",
    ];

    [Fact]
    public void NoCeAdverbs() =>
        Assert.Empty(Words.Where(w => Regex.IsMatch(w, "(ca|ce|ça|çe)$") && !CeNouns.Contains(w)).ToList());

    [Fact]
    public void NoInflectedForms() => Assert.Empty(Words.Intersect(NotBaseForms).ToList());
}
