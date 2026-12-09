using System.Globalization;
using System.Text;

namespace FunBox.Api.Games.IsimSehir;

/// <summary>Categories, the letter pool and how answers are cleaned and compared (Turkish rules).</summary>
public static class IsimSehirRules
{
    /// <summary>Category keys in their fixed display order.</summary>
    public static readonly string[] Categories = ["isim", "sehir", "ulke", "hayvan", "bitki", "esya", "meslek", "unlu", "yemek", "marka"];

    /// <summary>The Turkish alphabet without Ğ (no word starts with it).</summary>
    public const string Letters = "ABCÇDEFGHIİJKLMNOÖPRSŞTUÜVYZ";

    /// <summary>Letters that are left out unless the host turns them on.</summary>
    public static readonly string[] HardLetters = ["J", "V"];

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>NFC, invisible characters dropped, trimmed, inner spaces collapsed; null if nothing is left.</summary>
    public static string? Clean(string? text)
    {
        if (text is null) return null;
        string nfc;
        try { nfc = text.Normalize(); }
        catch (ArgumentException) { return null; } // a lone surrogate
        var sb = new StringBuilder(nfc.Length);
        foreach (var r in nfc.EnumerateRunes())
        {
            var cat = Rune.GetUnicodeCategory(r);
            if (cat == UnicodeCategory.Control || (cat == UnicodeCategory.Format && r.Value != 0x200D)) continue;
            sb.Append(r.ToString());
        }
        var s = string.Join(' ', sb.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return s.Length == 0 ? null : s;
    }

    /// <summary>Whether a cleaned answer starts with the letter: İ/I, Ç/C, Ş/S, Ö/O, Ü/U are different letters.</summary>
    public static bool StartsWith(string text, char letter) => text.Length > 0 && char.ToUpper(text[0], Tr) == letter;

    /// <summary>What two answers must share to count as the same word.</summary>
    public static string SameKey(string text) => text.ToLower(Tr);
}
