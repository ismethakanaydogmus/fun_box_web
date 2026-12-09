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
    public async Task HardLetters_ComeUpOnlyWhenTurnedOn()
    {
        var seen = new HashSet<char>();
        for (var game = 0; game < 200; game++)
        {
            var t = new IsimSehirTable();
            await t.Begin(Settings(hard: ["J", "V"]));
            seen.Add(t.V.Letter!.Value);
        }
        // (26/28)^200 ≈ 4e-7: with both on, J or V shows up
        Assert.True(seen.Contains('J') || seen.Contains('V'));
        Assert.DoesNotContain('Ğ', seen);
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

    // ---------- Task 3: scoring, results, finish ----------

    private static void Lock(IsimSehirTable t)
    {
        t.Time.Advance(TimeSpan.FromSeconds(t.V.RemainingMs / 1000.0));
        Assert.True(t.Session.Tick());
        Assert.Equal("scoring", t.V.Stage);
    }

    private static object S(IsimSehirTable t, string category, int points) => new { round = t.V.Round, category, points };

    private static Task<string?> Finish(IsimSehirTable t, Common.UserDto u) => t.Act(u, "finishScoring", new { round = t.V.Round });

    private static AnswerRow Row(IsimSehirView v, string category, Common.UserDto u) =>
        v.Board!.Single(b => b.Category == category).Rows.Single(r => r.User == u.Id);

    [Fact]
    public async Task Board_ShowsEveryAnswer_SameWordsCounted()
    {
        var t = new IsimSehirTable(others: 2);
        await t.Begin();
        var same = W(t, "erem");
        Assert.Null(await t.Act(t.Host, "answer", A(t, "isim", same)));
        Assert.Null(await t.Act(t[1], "answer", A(t, "isim", same.ToLower(new System.Globalization.CultureInfo("tr-TR")) + " ")));
        Assert.Null(await t.Act(t[2], "answer", A(t, "isim", W(t, "aan"))));
        Assert.Null(await t.Act(t[1], "answer", A(t, "sehir", L(t) == 'Z' ? "Ankara" : "Zonguldak")));
        Lock(t);

        var v = t.View(t[2]);
        Assert.Equal(["isim", "sehir", "ulke", "hayvan", "bitki", "esya"], v.Board!.Select(b => b.Category));
        Assert.Equal([t.Host.Id, t[1].Id, t[2].Id], v.Board[0].Rows.Select(r => r.User));
        Assert.Equal((same, true, 2, (int?)null), (Row(v, "isim", t.Host).Text, Row(v, "isim", t.Host).Valid, Row(v, "isim", t.Host).Same, Row(v, "isim", t.Host).Points));
        Assert.Equal(2, Row(v, "isim", t[1]).Same);
        Assert.Equal(1, Row(v, "isim", t[2]).Same);
        Assert.Equal((null, false, (int?)0), (Row(v, "sehir", t.Host).Text, Row(v, "sehir", t.Host).Valid, Row(v, "sehir", t.Host).Points));
        Assert.Equal((false, (int?)0), (Row(v, "sehir", t[1]).Valid, Row(v, "sehir", t[1]).Points));
    }

    [Fact]
    public async Task Score_OnlyOwnValidAnswers_Visible()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        Assert.Null(await t.Act(t.Host, "answer", A(t, "isim", W(t))));
        Assert.Equal("Şu an puanlama yok.", await t.Act(t.Host, "score", S(t, "isim", 10)));
        Lock(t);

        Assert.Null(await t.Act(t.Host, "score", S(t, "isim", 10)));
        Assert.Equal("Bu cevap puanlanamaz.", await t.Act(t.Host, "score", S(t, "sehir", 10)));
        Assert.Equal("Puan 10, 5 ya da 0 olmalı.", await t.Act(t.Host, "score", S(t, "isim", 7)));
        Assert.Equal("Bu cevap puanlanamaz.", await t.Act(t[1], "score", S(t, "isim", 10))); // p1 left it empty

        Assert.Equal(10, Row(t.View(t[1]), "isim", t.Host).Points);
        Assert.Null(await t.Act(t.Host, "score", S(t, "isim", 5))); // can change their mind before finishing
        Assert.Equal(5, Row(t.View(t[1]), "isim", t.Host).Points);
    }

    [Fact]
    public async Task FinishScoring_NeedsAllOwnScored_ThenLocks()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        Assert.Null(await t.Act(t.Host, "answer", A(t, "isim", W(t))));
        Assert.Null(await t.Act(t.Host, "answer", A(t, "ulke", W(t))));
        Lock(t);
        Assert.Null(await t.Act(t.Host, "score", S(t, "isim", 10)));

        Assert.Equal("Önce tüm cevaplarını puanla.", await Finish(t, t.Host));
        Assert.Null(await t.Act(t.Host, "score", S(t, "ulke", 0)));
        Assert.Null(await Finish(t, t.Host));

        Assert.Equal([t.Host.Id], t.View(t[1]).Finished);
        Assert.Equal("Puanlamanı bitirdin.", await t.Act(t.Host, "score", S(t, "isim", 5)));
        Assert.Equal("scoring", t.V.Stage); // p1 hasn't finished
    }

    [Fact]
    public async Task Scoring_ClosesWhenAllConnectedFinished()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        Assert.Null(await t.Act(t.Host, "answer", A(t, "isim", W(t))));
        Assert.Null(await t.Act(t[1], "answer", A(t, "isim", W(t, "baska"))));
        Lock(t);
        t.SetConnected(t[1], false);

        Assert.Null(await t.Act(t.Host, "score", S(t, "isim", 10)));
        Assert.Null(await Finish(t, t.Host));

        var v = t.V;
        Assert.Equal("result", v.Stage);
        Assert.Equal(0, Row(v, "isim", t[1]).Points); // never scored → 0
        Assert.Equal((10, 0), (v.Players[0].RoundPoints, v.Players[1].RoundPoints));
    }

    [Fact]
    public async Task Scoring_ClosesWhenSomeoneDisconnectsAndEveryoneElseIsDone()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        Lock(t);
        Assert.Null(await Finish(t, t.Host));

        t.SetConnected(t[1], false);

        Assert.True(t.Session.Tick());
        Assert.Equal("result", t.V.Stage);
    }

    [Fact]
    public async Task Scoring_TimesOutAfter60s()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        Assert.Null(await t.Act(t.Host, "answer", A(t, "isim", W(t))));
        Lock(t);
        t.Time.Advance(TimeSpan.FromSeconds(59));
        Assert.False(t.Session.Tick());

        t.Time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(t.Session.Tick());

        Assert.Equal(("result", 0), (t.V.Stage, Row(t.V, "isim", t.Host).Points));
    }

    [Fact]
    public async Task Result_TotalsAndRoundPoints()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        Assert.Null(await t.Act(t.Host, "answer", A(t, "isim", W(t))));
        Assert.Null(await t.Act(t.Host, "answer", A(t, "sehir", W(t))));
        Lock(t);
        Assert.Null(await t.Act(t.Host, "score", S(t, "isim", 10)));
        Assert.Null(await t.Act(t.Host, "score", S(t, "sehir", 5)));
        Assert.Null(await Finish(t, t.Host));
        Assert.Null(await Finish(t, t[1]));

        Assert.Equal((15, 15), (t.V.Players[0].RoundPoints, t.V.Players[0].Total));

        Assert.Null(await t.Act(t.Host, "next"));
        Assert.Equal((0, 15), (t.V.Players[0].RoundPoints, t.V.Players[0].Total));
    }

    [Fact]
    public async Task NextRound_FollowsCurrentHost()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        Assert.Null(await t.Act(t.Host, "answer", A(t, "isim", W(t))));
        var oldHost = t.Host;
        Assert.Equal("Şu an sonraki tur yok.", await t.Act(t.Host, "next"));
        Lock(t);
        Assert.Null(await t.Act(t.Host, "score", S(t, "isim", 10)));
        Assert.Null(await Finish(t, t.Host));
        Assert.Null(await Finish(t, t[1]));
        var first = L(t);

        t.Host = t[1];
        Assert.Equal(HostOnly, await t.Act(oldHost, "next"));
        Assert.Null(await t.Act(t.Host, "next"));

        var v = t.View(oldHost);
        Assert.Equal(("writing", 2, 90_000), (v.Stage, v.Round, v.RemainingMs));
        Assert.NotEqual(first, v.Letter);
        Assert.Empty(v.Mine);
        Assert.Empty(v.Finished);
        Assert.Null(v.Board);
    }

    [Fact]
    public async Task LastRound_FinishesWithWinners_TieAllowed()
    {
        var t = new IsimSehirTable();
        await t.Begin(Settings(rounds: 10, hard: ["J", "V"]));
        for (var round = 1; round <= 10; round++)
        {
            Assert.Empty(t.V.Winners);
            Lock(t);
            Assert.Null(await Finish(t, t.Host));
            Assert.Null(await Finish(t, t[1]));
            Assert.Null(await t.Act(t.Host, "next"));
        }

        Assert.True(t.Session.IsFinished);
        Assert.Equal("finished", t.V.Stage);
        Assert.Equal(10, t.Session.LettersUsed.Distinct().Count());
        Assert.Equal([t.Host.Id, t[1].Id], t.V.Winners);
    }

    [Fact]
    public async Task Winner_IsHighestTotal()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        for (var round = 1; round <= 5; round++)
        {
            Assert.Null(await t.Act(t[1], "answer", A(t, "isim", W(t))));
            Lock(t);
            Assert.Null(await t.Act(t[1], "score", S(t, "isim", 10)));
            Assert.Null(await Finish(t, t[1]));
            Assert.Null(await Finish(t, t.Host));
            Assert.Null(await t.Act(t.Host, "next"));
        }

        Assert.Equal([t[1].Id], t.V.Winners);
        Assert.Equal(50, t.V.Players.Single(p => p.User.Id == t[1].Id).Total);
    }

    // ---------- Final review fixes ----------

    [Fact]
    public async Task LateAnswer_LocksTheRound_AndTheNextTickBroadcastsIt()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        t.Time.Advance(TimeSpan.FromSeconds(90));

        Assert.Equal("Süre doldu.", await t.Act(t.Host, "answer", A(t, "isim", W(t)))); // refused: the hub won't broadcast

        Assert.True(t.Session.Tick()); // so the clock must
        Assert.False(t.Session.Tick());
    }

    [Fact]
    public async Task LateScore_ClosesScoring_AndTheNextTickBroadcastsIt()
    {
        var t = new IsimSehirTable();
        await t.Begin();
        Assert.Null(await t.Act(t.Host, "answer", A(t, "isim", W(t))));
        Lock(t);
        t.Time.Advance(TimeSpan.FromSeconds(60));

        Assert.Equal("Şu an puanlama yok.", await t.Act(t.Host, "score", S(t, "isim", 10)));

        Assert.Equal("result", t.V.Stage);
        Assert.True(t.Session.Tick());
    }
}
