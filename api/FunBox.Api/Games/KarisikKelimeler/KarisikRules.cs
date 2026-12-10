namespace FunBox.Api.Games.KarisikKelimeler;

/// <summary>Word lengths, grouped so every game gets short, medium and long words alike (points follow the length).</summary>
public enum WordBand { Short, Medium, Long }

public static class KarisikRules
{
    /// <summary>4–5 letters short, 6–7 medium, 8–9 long.</summary>
    public static WordBand BandOf(int length) => length <= 5 ? WordBand.Short : length <= 7 ? WordBand.Medium : WordBand.Long;
}
