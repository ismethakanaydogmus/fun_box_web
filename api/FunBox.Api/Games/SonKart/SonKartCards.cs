namespace FunBox.Api.Games.SonKart;

/// <summary>
/// One card. <paramref name="Kind"/> is "sayi", "atla", "don", "arti2", "renk" or "arti4"; <paramref name="Number"/> is
/// 1–9 for "sayi", else 0; <paramref name="Color"/> is null only for the two wild kinds.
/// </summary>
public sealed record Card(int Id, string? Color, string Kind, int Number);

/// <summary>The Son Kart deck and the rules that need nothing but cards.</summary>
public static class SonKartCards
{
    public static readonly string[] Colors = ["kiremit", "hardal", "cuha", "murdum"];
    private static readonly string[] Symbols = ["atla", "don", "arti2"];

    /// <summary>104 cards, ids 0..103: per colour 1–9 twice, then two each of atla, don, arti2; then 4 renk, 4 arti4.</summary>
    public static List<Card> NewDeck()
    {
        var deck = new List<Card>(104);
        void Add(string? color, string kind, int number) => deck.Add(new Card(deck.Count, color, kind, number));
        foreach (var color in Colors)
        {
            for (var n = 1; n <= 9; n++) { Add(color, "sayi", n); Add(color, "sayi", n); }
            foreach (var s in Symbols) { Add(color, s, 0); Add(color, s, 0); }
        }
        for (var i = 0; i < 4; i++) Add(null, "renk", 0);
        for (var i = 0; i < 4; i++) Add(null, "arti4", 0);
        return deck;
    }

    public static bool IsWild(Card c) => c.Kind is "renk" or "arti4";

    /// <summary>Same colour as the one in play, same number, or same symbol; wilds always.</summary>
    public static bool CanPlay(Card c, Card top, string color) =>
        IsWild(c)
        || c.Color == color
        || (c.Kind == "sayi" ? top.Kind == "sayi" && c.Number == top.Number : c.Kind == top.Kind);

    public static int Points(Card c) => c.Kind switch
    {
        "sayi" => c.Number,
        "renk" or "arti4" => 25,
        _ => 10,
    };

    public static int Penalty(Card c) => c.Kind switch { "arti2" => 2, "arti4" => 4, _ => 0 };

    private static int KindOrder(string kind) => kind switch
    {
        "sayi" => 0, "atla" => 1, "don" => 2, "arti2" => 3, "renk" => 4, _ => 5,
    };

    /// <summary>By colour (wilds last), then numbers up, then atla, don, arti2; wilds as renk, arti4.</summary>
    public static List<Card> Sorted(IEnumerable<Card> cards) =>
        cards.OrderBy(c => c.Color is null ? Colors.Length : Array.IndexOf(Colors, c.Color))
            .ThenBy(c => KindOrder(c.Kind))
            .ThenBy(c => c.Number)
            .ThenBy(c => c.Id)
            .ToList();
}
