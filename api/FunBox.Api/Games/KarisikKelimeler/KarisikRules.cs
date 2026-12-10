using System.Globalization;

namespace FunBox.Api.Games.KarisikKelimeler;

/// <summary>Word lengths, grouped so every game gets short, medium and long words alike (points follow the length).</summary>
public enum WordBand { Short, Medium, Long }

public static class KarisikRules
{
    public const int RoundSeconds = 45, HintSecondsLeft = 20, MaxGuessLength = 20, MaxFeed = 200;
    public static readonly TimeSpan GuessCooldown = TimeSpan.FromSeconds(1);

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>4–5 letters short, 6–7 medium, 8–9 long.</summary>
    public static WordBand BandOf(int length) => length <= 5 ? WordBand.Short : length <= 7 ? WordBand.Medium : WordBand.Long;

    /// <summary>How guesses are compared: Turkish lower case ("I" → "ı", "İ" → "i"), no surrounding spaces.</summary>
    public static string Normalize(string text) => text.Trim().ToLower(Tr);

    /// <summary>Points for the first right guess: the empty answer boxes, so one less once the first letter is shown.</summary>
    public static int Points(int length, bool hinted) => hinted ? length - 1 : length;

    /// <summary>Shuffles the letters (Fisher–Yates; <paramref name="next"/>(n) gives 0..n−1) into an order unlike the word.</summary>
    public static string Scramble(string word, Func<int, int> next)
    {
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var letters = word.ToCharArray();
            for (var i = letters.Length - 1; i > 0; i--)
            {
                var j = next(i + 1);
                (letters[i], letters[j]) = (letters[j], letters[i]);
            }
            var s = new string(letters);
            if (s != word) return s;
        }
        // An unlucky run: swap the first two letters that differ.
        var chars = word.ToCharArray();
        var k = Array.FindIndex(chars, c => c != chars[0]);
        if (k > 0) (chars[0], chars[k]) = (chars[k], chars[0]);
        return new string(chars);
    }
}
