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
            Assert.Single(t.Session.LettersUsed);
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

    // ---------- Task 2: writing ----------

    private static char L(IsimSehirTable t) => t.V.Letter!.Value;

    /// <summary>A word that starts with this round's letter.</summary>
    private static string W(IsimSehirTable t, string rest = "kelime") => L(t) + rest;

    private static object A(IsimSehirTable t, string category, string text) => new { round = t.V.Round, category, text };

    private static async Task FillAll(IsimSehirTable t, Common.UserDto u, string rest = "kelime")
    {
        foreach (var c in t.V.Settings.Categories) Assert.Null(await t.Act(u, "answer", A(t, c, W(t, rest + c))));
    }

    [Fact]
    public async Task Answer_SavedAndOnlyVisibleToItsAuthor()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        var word = W(t, "  zürafa ");
        Assert.Null(await t.Act(t.Host, "answer", A(t, "isim", word)));

        Assert.Equal(IsimSehirRules.Clean(word), t.V.Mine["isim"]);
        var other = t.View(t[1]);
        Assert.Empty(other.Mine);
        Assert.Equal(1, other.Filled[t.Host.Id]);
        Assert.Equal(0, other.Filled[t[1].Id]);
        Assert.Null(other.Board);
    }

    [Fact]
    public async Task Answer_Validation()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        var late = t.Add("late");

        Assert.Equal("Kategori bulunamadı.", await t.Act(t.Host, "answer", A(t, "marka", W(t)))); // not chosen in settings
        Assert.Equal("Cevap en fazla 30 karakter olabilir.", await t.Act(t.Host, "answer", A(t, "isim", W(t, new string('a', 30)))));
        Assert.Null(await t.Act(t.Host, "answer", new { round = 7, category = "isim", text = W(t) }));
        Assert.Empty(t.V.Mine); // a stale round is ignored
        Assert.Equal("Bu turda oynamıyorsun.", await t.Act(late, "answer", A(t, "isim", W(t))));

        Assert.Null(await t.Act(t.Host, "answer", A(t, "isim", W(t))));
        Assert.Null(await t.Act(t.Host, "answer", A(t, "isim", "   ")));
        Assert.Empty(t.V.Mine); // clearing a field removes the draft
    }

    [Fact]
    public async Task Done_RequiresAllCategoriesWithTheLetter()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        const string Msg = "Önce tüm kategorileri harfe uygun doldur.";
        Assert.Equal(Msg, await t.Act(t.Host, "done", new { round = 1 }));

        await FillAll(t, t.Host);
        var wrong = L(t) == 'Z' ? "Ankara" : "Zonguldak";
        Assert.Null(await t.Act(t.Host, "answer", A(t, "sehir", wrong)));
        Assert.Equal(Msg, await t.Act(t.Host, "done", new { round = 1 }));
    }

    [Fact]
    public async Task Done_StartsTenSecondCountdown()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        await FillAll(t, t.Host);
        t.Time.Advance(TimeSpan.FromSeconds(30));

        Assert.Null(await t.Act(t.Host, "done", new { round = 1 }));

        Assert.Equal((true, 10_000), (t.View(t[1]).Final, t.View(t[1]).RemainingMs));
    }

    [Fact]
    public async Task Done_NearTheEnd_KeepsTheShorterTime()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        await FillAll(t, t.Host);
        t.Time.Advance(TimeSpan.FromSeconds(85));

        Assert.Null(await t.Act(t.Host, "done", new { round = 1 }));

        Assert.Equal((true, 5_000), (t.V.Final, t.V.RemainingMs));
    }

    [Fact]
    public async Task Done_Twice_DoesNotExtendCountdown()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        await FillAll(t, t.Host);
        await FillAll(t, t[1], "baska");
        Assert.Null(await t.Act(t.Host, "done", new { round = 1 }));
        t.Time.Advance(TimeSpan.FromSeconds(5));

        Assert.Null(await t.Act(t[1], "done", new { round = 1 }));
        Assert.Null(await t.Act(t.Host, "done", new { round = 1 }));

        Assert.Equal(5_000, t.V.RemainingMs);
    }

    [Fact]
    public async Task TimeUp_TickLocksAndOpensScoring()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        Assert.Null(await t.Act(t.Host, "answer", A(t, "isim", W(t))));
        t.Time.Advance(TimeSpan.FromSeconds(89));
        Assert.False(t.Session.Tick());

        t.Time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(t.Session.Tick());

        var v = t.View(t[1]);
        Assert.Equal(("scoring", 60_000), (v.Stage, v.RemainingMs));
        Assert.NotNull(v.Board);
        Assert.Equal("Süre doldu.", await t.Act(t.Host, "answer", A(t, "isim", W(t, "baska"))));
    }

    [Fact]
    public async Task FinalCountdown_EndsTheRound()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        await FillAll(t, t.Host);
        Assert.Null(await t.Act(t.Host, "done", new { round = 1 }));
        t.Time.Advance(TimeSpan.FromSeconds(10));

        Assert.True(t.Session.Tick());
        Assert.Equal("scoring", t.V.Stage);
    }

    [Fact]
    public async Task Answer_AfterTimeIsUp_RejectedEvenBeforeTick()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        t.Time.Advance(TimeSpan.FromSeconds(90));

        Assert.Equal("Süre doldu.", await t.Act(t.Host, "answer", A(t, "isim", W(t))));
        Assert.Equal("scoring", t.V.Stage);
        Assert.Empty(t.V.Mine);
    }

    [Fact]
    public async Task Draft_SurvivesDisconnect()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        Assert.Null(await t.Act(t[1], "answer", A(t, "ulke", W(t))));

        t.SetConnected(t[1], false);
        t.SetConnected(t[1], true);

        Assert.Equal(W(t), t.View(t[1]).Mine["ulke"]);
    }
}
