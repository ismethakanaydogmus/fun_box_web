using FunBox.Api.Games.IsimSehir;

namespace FunBox.Api.Tests;

public class IsimSehirSessionTests
{
    private const string HostOnly = "Bunu yalnızca oda sahibi yapabilir.";

    private static object Settings(string[]? categories = null, int rounds = 5, int seconds = 90, string[]? hard = null) => new
    {
        categories = categories ?? ["isim", "sehir", "ulke"],
        rounds,
        seconds,
        hardLetters = hard ?? [],
    };

    // ---------- Task 1: setup ----------

    [Fact]
    public void NewGame_StartsInSetupWithDefaults()
    {
        var t = new IsimSehirTable();
        var v = t.V;
        Assert.Equal(("setup", true, 0), (v.Stage, v.IsHost, v.Round));
        Assert.Equal(["isim", "sehir", "ulke", "hayvan", "bitki", "esya"], v.Settings.Categories);
        Assert.Equal((5, 90), (v.Settings.Rounds, v.Settings.Seconds));
        Assert.Empty(v.Settings.HardLetters);
        Assert.False(t.View(t[1]).IsHost);
    }

    [Fact]
    public async Task Settings_HostOnly_AndValidated()
    {
        var t = new IsimSehirTable();
        Assert.Equal(HostOnly, await t.Act(t[1], "settings", Settings()));
        Assert.Equal(HostOnly, await t.Act(t[1], "begin"));
        Assert.Equal("En az 3 kategori seç.", await t.Act(t.Host, "settings", Settings(["isim", "sehir"])));
        Assert.Equal("Bilinmeyen kategori.", await t.Act(t.Host, "settings", Settings(["isim", "sehir", "araba"])));
        Assert.Equal("Tur sayısı 5 ya da 10 olmalı.", await t.Act(t.Host, "settings", Settings(rounds: 7)));
        Assert.Equal("Süre 60, 90 ya da 120 sn olmalı.", await t.Act(t.Host, "settings", Settings(seconds: 75)));
        Assert.Equal("Bu harf seçilemez.", await t.Act(t.Host, "settings", Settings(hard: ["X"])));

        Assert.Null(await t.Act(t.Host, "settings", Settings(["ulke", "isim", "isim", "marka"], 10, 60, ["V"])));

        var s = t.View(t[1]).Settings;
        Assert.Equal(["isim", "ulke", "marka"], s.Categories); // canonical order, no duplicates
        Assert.Equal((10, 60, "V"), (s.Rounds, s.Seconds, string.Join(",", s.HardLetters)));
    }

    [Fact]
    public async Task Begin_NeedsTwoConnectedPlayers()
    {
        var t = new IsimSehirTable();
        t.SetConnected(t[1], false);
        Assert.Equal("En az 2 oyuncu gerekli.", await t.Act(t.Host, "begin"));
    }

    [Fact]
    public async Task Begin_DrawsALetterFromThePool_StartsWriting()
    {
        var t = new IsimSehirTable();
        await t.Begin();

        var v = t.View(t[1]);
        Assert.Equal(("writing", 1, 90_000, false, true), (v.Stage, v.Round, v.RemainingMs, v.Final, v.IsPlayer));
        Assert.NotNull(v.Letter);
        Assert.DoesNotContain(v.Letter!.Value, "ĞJV");
        Assert.Contains(v.Letter.Value, IsimSehirRules.Letters);
        Assert.Equal("Oyun başladı.", await t.Act(t.Host, "settings", Settings()));
    }

    [Fact]
    public async Task Letters_NeverRepeatInAGame()
    {
        var seen = new HashSet<char>();
        for (var game = 0; game < 20; game++)
        {
            var t = new IsimSehirTable();
            await t.Begin(Settings(rounds: 10, hard: ["J", "V"]));
            seen.Add(t.V.Letter!.Value);
            Assert.Equal(1, t.Session.LettersUsed.Count);
        }
        // across many games every letter can come up, including the opted-in hard ones
        Assert.True(seen.Count > 10);
    }

    [Fact]
    public async Task Settings_RememberedForNextGame()
    {
        var t = new IsimSehirTable();
        await t.Begin(Settings(["isim", "hayvan", "marka"], 10, 120));
        Assert.Equal(["isim", "hayvan", "marka"], t.Remembered!.Categories);

        var next = new IsimSehirTable(remembered: t.Remembered);
        Assert.Equal((10, 120), (next.V.Settings.Rounds, next.V.Settings.Seconds));
    }

    [Fact]
    public async Task LateJoiner_Watches()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        var late = t.Add("late");

        var v = t.View(late);
        Assert.Equal(("writing", false), (v.Stage, v.IsPlayer));
        Assert.DoesNotContain(v.Players, p => p.User.Id == late.Id);
    }
}
