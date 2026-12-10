using FunBox.Api.Games.SonKart;

namespace FunBox.Api.Tests;

public class SonKartCardsTests
{
    static Card N(string color, int n) => new(0, color, "sayi", n);
    static Card S(string color, string kind) => new(0, color, kind, 0);
    static readonly Card Wild = new(0, null, "renk", 0);
    static readonly Card Wild4 = new(0, null, "arti4", 0);

    [Fact]
    public void NewDeck_Has104_WithTheRightCounts()
    {
        var deck = SonKartCards.NewDeck();
        Assert.Equal(104, deck.Count);
        Assert.Equal(Enumerable.Range(0, 104), deck.Select(c => c.Id));
        foreach (var color in SonKartCards.Colors)
        {
            var mine = deck.Where(c => c.Color == color).ToList();
            Assert.Equal(24, mine.Count);
            for (var n = 1; n <= 9; n++) Assert.Equal(2, mine.Count(c => c.Kind == "sayi" && c.Number == n));
            foreach (var k in new[] { "atla", "don", "arti2" }) Assert.Equal(2, mine.Count(c => c.Kind == k));
        }
        Assert.Equal(4, deck.Count(c => c.Kind == "renk" && c.Color == null));
        Assert.Equal(4, deck.Count(c => c.Kind == "arti4" && c.Color == null));
        Assert.DoesNotContain(deck, c => c.Kind == "sayi" && c.Number == 0);
    }

    [Fact]
    public void CanPlay_MatchesColorNumberOrSymbol()
    {
        Assert.True(SonKartCards.CanPlay(N("kiremit", 9), N("kiremit", 5), "kiremit"));
        Assert.True(SonKartCards.CanPlay(N("cuha", 5), N("hardal", 5), "hardal"));
        Assert.True(SonKartCards.CanPlay(S("murdum", "atla"), S("kiremit", "atla"), "kiremit"));
        Assert.False(SonKartCards.CanPlay(N("hardal", 7), N("kiremit", 5), "kiremit"));
        Assert.False(SonKartCards.CanPlay(S("hardal", "don"), N("kiremit", 5), "kiremit"));
        Assert.True(SonKartCards.CanPlay(N("murdum", 3), Wild, "murdum"));
        Assert.False(SonKartCards.CanPlay(N("kiremit", 3), Wild, "murdum"));
        Assert.True(SonKartCards.CanPlay(Wild, N("kiremit", 5), "kiremit"));
        Assert.True(SonKartCards.CanPlay(Wild4, S("hardal", "arti2"), "hardal"));
    }

    [Fact]
    public void Points_PerKind()
    {
        Assert.Equal(7, SonKartCards.Points(N("kiremit", 7)));
        Assert.Equal(10, SonKartCards.Points(S("kiremit", "atla")));
        Assert.Equal(10, SonKartCards.Points(S("kiremit", "don")));
        Assert.Equal(10, SonKartCards.Points(S("kiremit", "arti2")));
        Assert.Equal(25, SonKartCards.Points(Wild));
        Assert.Equal(25, SonKartCards.Points(Wild4));
        Assert.Equal((2, 4, 0), (SonKartCards.Penalty(S("cuha", "arti2")), SonKartCards.Penalty(Wild4), SonKartCards.Penalty(Wild)));
    }

    [Fact]
    public void Sorted_ByColorThenNumberThenSymbol()
    {
        var cards = new[] { Wild4, S("hardal", "atla"), N("murdum", 1), Wild, N("hardal", 9), S("hardal", "arti2"), N("kiremit", 4), N("hardal", 2), S("hardal", "don") };
        var sorted = SonKartCards.Sorted(cards).Select(c => $"{c.Color}:{c.Kind}:{c.Number}");
        Assert.Equal(
            ["kiremit:sayi:4", "hardal:sayi:2", "hardal:sayi:9", "hardal:atla:0", "hardal:don:0", "hardal:arti2:0", "murdum:sayi:1", ":renk:0", ":arti4:0"],
            sorted);
    }
}
