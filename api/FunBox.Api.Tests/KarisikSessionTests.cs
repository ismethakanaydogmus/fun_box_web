using FunBox.Api.Games.KarisikKelimeler;

namespace FunBox.Api.Tests;

public class KarisikSessionTests
{
    private static int Total(KarisikTable t, int i) => t.V.Players.Single(p => p.User.Id == t[i].Id).Total;

    // ---------- setup ----------

    [Fact]
    public async Task Settings_HostOnly_Validated_AndRemembered()
    {
        var t = new KarisikTable();
        Assert.Equal(new KarisikSettings(10), t.V.Settings);
        Assert.Equal("Bunu yalnızca oda sahibi yapabilir.", await t.Act(t[1], "settings", new { words = 20 }));
        Assert.Equal("Kelime sayısı 10, 15, 20, 30, 40 ya da 50 olmalı.", await t.Act(t.Host, "settings", new { words = 25 }));
        Assert.Null(await t.Act(t.Host, "settings", new { words = 50 }));
        Assert.Equal(new KarisikSettings(50), t.View(t[1]).Settings);

        await t.Begin();
        Assert.Equal(new KarisikSettings(50), t.Remembered);
        Assert.Equal("Oyun başladı.", await t.Act(t.Host, "settings", new { words = 10 }));
        Assert.Equal(new KarisikSettings(50), new KarisikTable(remembered: t.Remembered).V.Settings);
    }

    [Fact]
    public async Task Begin_NeedsTwoConnectedPlayers()
    {
        var t = new KarisikTable();
        t.SetConnected(t[1], false);
        Assert.Equal("En az 2 oyuncu gerekli.", await t.Act(t.Host, "begin"));
        Assert.Equal("setup", t.V.Stage);
        Assert.Equal("Bunu yalnızca oda sahibi yapabilir.", await t.Act(t[1], "begin"));
    }

    [Fact]
    public async Task Begin_WithAnEmptyPool_StaysInSetup()
    {
        var t = new KarisikTable(words: []);
        Assert.Equal("Kelime bulunamadı.", await t.Act(t.Host, "begin"));
        Assert.Equal("setup", t.V.Stage);
        Assert.False(t.V.IsPlayer);
    }

    [Fact]
    public async Task Begin_StartsRound()
    {
        var t = new KarisikTable();
        await t.Begin();
        var v = t.View(t[1]);

        Assert.Equal(("playing", 1, 5), (v.Stage, v.Round, v.Length));
        Assert.NotEqual("kalem", v.Scrambled);
        Assert.Equal("kalem".Order(), v.Scrambled!.Order());
        Assert.Null(v.Word);
        Assert.Null(v.Hint);
        Assert.Null(v.Solved);
        Assert.Empty(v.Feed);
        Assert.Equal(45_000, v.RemainingMs);
        Assert.True(v.IsPlayer);
    }

    [Fact]
    public async Task Bands_RotateInTheShuffledOrder()
    {
        var rng = new Random(3);
        var words = new FakeKarisikWords("kalem", "deniz", "masa", "pencere", "kelebek", "bardak", "kütüphane", "buzdolabı", "yumurtacı");
        var t = new KarisikTable(words: []);
        var s = new KarisikSession(() => t.Host.Id, () => t.Players, words, t.Time, null, _ => { }, rng.Next);
        Assert.Null(await s.HandleAsync(t.Host.Id, "begin", System.Text.Json.JsonSerializer.SerializeToElement(new { })));
        for (var round = 1; round < 6; round++)
        {
            t.Time.Advance(TimeSpan.FromSeconds(45));
            s.Tick();
            Assert.Null(await s.HandleAsync(t.Host.Id, "next", System.Text.Json.JsonSerializer.SerializeToElement(new { round })));
        }

        Assert.Equal(6, words.Draws.Count);
        Assert.Equal(3, words.Draws.Take(3).Distinct().Count());
        Assert.Equal(words.Draws.Take(3), words.Draws.Skip(3));
    }

    // ---------- guessing ----------

    [Fact]
    public async Task Guess_GoesToTheFeed_ForEveryone()
    {
        var t = new KarisikTable(others: 2);
        await t.Begin();
        Assert.Null(await t.Guess(t[1], " Kelam "));

        var row = Assert.Single(t.View(t[2]).Feed);
        Assert.Equal(new FeedRow(1, t[1].Id, "Kelam", false, 0), row);
        Assert.Equal("playing", t.V.Stage);
    }

    [Fact]
    public async Task Guess_Validation()
    {
        var t = new KarisikTable();
        Assert.Equal("Oyun başlamadı.", await t.Act(t.Host, "guess", new { round = 0, text = "kalem" }));
        await t.Begin();
        var late = t.Add("late");

        Assert.Equal("Tahmin boş olamaz.", await t.Guess(t.Host, "   "));
        Assert.Equal("Tahmin en fazla 20 karakter olabilir.", await t.Guess(t.Host, new string('a', 21)));
        Assert.Null(await t.Guess(t.Host, new string('a', 20)));
        Assert.Equal("Bu turda oynamıyorsun.", await t.Guess(late, "kalem"));
        Assert.Equal("Tur bitti.", await t.Act(t.Host, "guess", new { round = 7, text = "kalem" })); // another round: refused, nothing to broadcast
        Assert.Single(t.V.Feed);
    }

    [Fact]
    public async Task Guess_Cooldown_OneSecond()
    {
        var t = new KarisikTable();
        await t.Begin();
        Assert.Null(await t.Guess(t.Host, "elma"));

        t.Time.Advance(TimeSpan.FromMilliseconds(500));
        Assert.Equal("Biraz bekle.", await t.Guess(t.Host, "armut", wait: false));
        Assert.Equal(500, t.V.CooldownMs);
        Assert.Equal(0, t.View(t[1]).CooldownMs);
        Assert.Single(t.V.Feed);

        t.Time.Advance(TimeSpan.FromMilliseconds(500));
        Assert.Null(await t.Guess(t.Host, "armut", wait: false));
        Assert.Equal(2, t.V.Feed.Count);
    }

    [Theory]
    [InlineData("kalem", "KALEM", true)]
    [InlineData("kalem", " Kalem ", true)]
    [InlineData("ışık", "IŞIK", true)]
    [InlineData("ışık", "ışık", true)]
    [InlineData("ışık", "isik", false)]
    [InlineData("incir", "İNCİR", true)]
    public async Task Guess_MatchesTurkishCaseAndSpaces(string word, string guess, bool correct)
    {
        var t = new KarisikTable(words: [word]);
        await t.Begin();
        Assert.Null(await t.Guess(t[1], guess));
        Assert.Equal(correct, t.V.Feed.Single().Correct);
        Assert.Equal(correct ? "roundOver" : "playing", t.V.Stage);
    }

    [Fact]
    public async Task CorrectGuess_EndsRound_GivesLengthPoints()
    {
        var t = new KarisikTable();
        await t.Begin();
        Assert.Null(await t.Guess(t.Host, "kelam"));
        Assert.Null(await t.Guess(t[1], "Kalem"));

        var v = t.View(t.Host);
        Assert.Equal("roundOver", v.Stage);
        Assert.Equal(new Solved(t[1].Id, 5), v.Solved);
        Assert.Equal("kalem", v.Word);
        Assert.Equal(new FeedRow(2, t[1].Id, "Kalem", true, 5), v.Feed[1]);
        Assert.Equal((5, 0), (Total(t, 1), Total(t, 0)));
        Assert.Equal(0, v.RemainingMs);
        Assert.Equal("Tur bitti.", await t.Guess(t.Host, "kalem"));
    }

    [Fact]
    public async Task CorrectAfterHint_GivesOneLess()
    {
        var t = new KarisikTable();
        await t.Begin();
        t.Time.Advance(TimeSpan.FromSeconds(25));
        Assert.True(t.Session.Tick());
        Assert.Null(await t.Guess(t[1], "kalem", wait: false));
        Assert.Equal(new Solved(t[1].Id, 4), t.V.Solved);
        Assert.Equal(4, Total(t, 1));
    }

    [Fact]
    public async Task CorrectAtHintTime_BeforeTheHintWasShown_GivesFullPoints()
    {
        var t = new KarisikTable();
        await t.Begin();
        t.Time.Advance(TimeSpan.FromMilliseconds(25_300));
        Assert.Null(await t.Guess(t[1], "kalem", wait: false));
        Assert.Equal(new Solved(t[1].Id, 5), t.V.Solved);
    }

    [Fact]
    public async Task SecondCorrectGuess_IsRejected()
    {
        var t = new KarisikTable(others: 2);
        await t.Begin();
        Assert.Null(await t.Guess(t[1], "kalem"));
        Assert.Equal("Tur bitti.", await t.Guess(t[2], "kalem", wait: false));

        Assert.Single(t.V.Feed, r => r.Correct);
        Assert.Equal((5, 0), (Total(t, 1), Total(t, 2)));
    }

    // ---------- time ----------

    [Fact]
    public async Task Hint_OpensAt20sLeft_AndTickBroadcastsItOnce()
    {
        var t = new KarisikTable();
        await t.Begin();
        t.Time.Advance(TimeSpan.FromMilliseconds(24_900));
        Assert.False(t.Session.Tick());
        Assert.Null(t.View(t[1]).Hint);

        t.Time.Advance(TimeSpan.FromMilliseconds(100));
        Assert.True(t.Session.Tick());
        Assert.Equal("k", t.View(t[1]).Hint);
        Assert.Equal(20_000, t.V.RemainingMs);
        Assert.False(t.Session.Tick());
    }

    [Fact]
    public async Task TimeUp_NobodyScores_WordRevealed()
    {
        var t = new KarisikTable();
        await t.Begin();
        Assert.Null(await t.Guess(t.Host, "kelam"));
        t.Time.Advance(TimeSpan.FromSeconds(43));
        Assert.True(t.Session.Tick()); // the hint
        t.Time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(t.Session.Tick());

        var v = t.View(t[1]);
        Assert.Equal(("roundOver", "kalem"), (v.Stage, v.Word));
        Assert.Null(v.Solved);
        Assert.Single(v.Feed);
        Assert.All(v.Players, p => Assert.Equal(0, p.Total));
    }

    [Fact]
    public async Task LateGuess_ClosesRound_AndTheNextTickBroadcastsIt()
    {
        var t = new KarisikTable();
        await t.Begin();
        t.Time.Advance(TimeSpan.FromSeconds(45));

        Assert.Equal("Tur bitti.", await t.Guess(t[1], "kalem", wait: false));
        Assert.Equal("roundOver", t.V.Stage);
        Assert.Null(t.V.Solved);
        Assert.True(t.Session.Tick());
        Assert.False(t.Session.Tick());
    }

    [Fact]
    public async Task Feed_KeepsTheLast100()
    {
        var t = new KarisikTable(others: 9);
        await t.Begin();
        for (var second = 0; second < 11; second++)
        {
            t.Time.Advance(TimeSpan.FromSeconds(1));
            for (var i = 0; i < 10; i++)
                if (second * 10 + i < 105) Assert.Null(await t.Guess(t[i], "elma", wait: false));
        }

        Assert.Equal(100, t.V.Feed.Count);
        Assert.Equal(6, t.V.Feed[0].Id);
        Assert.Equal(105, t.V.Feed[^1].Id);
    }

    // ---------- next and finish ----------

    [Fact]
    public async Task Next_HostOnly_StartsNextWord_ClearsFeed()
    {
        var t = new KarisikTable();
        await t.Begin();
        Assert.Equal("Şu an sonraki kelime yok.", await t.Next());
        Assert.Null(await t.Guess(t[1], "kalem"));

        Assert.Equal("Bunu yalnızca oda sahibi yapabilir.", await t.Act(t[1], "next", new { round = 1 }));
        Assert.Null(await t.Act(t.Host, "next", new { round = 0 })); // an earlier round: ignored
        Assert.Equal("roundOver", t.V.Stage);

        Assert.Null(await t.Next());
        var v = t.View(t[1]);
        Assert.Equal(("playing", 2, 7), (v.Stage, v.Round, v.Length));
        Assert.Empty(v.Feed);
        Assert.Null(v.Solved);
        Assert.Null(v.Word);
        Assert.Equal(45_000, v.RemainingMs);
        Assert.Equal(5, Total(t, 1));
    }

    [Fact]
    public async Task Next_FollowsCurrentHost()
    {
        var t = new KarisikTable();
        await t.Begin();
        t.TimeUp();
        var old = t.Host;
        t.Host = t[1];
        Assert.Equal("Bunu yalnızca oda sahibi yapabilir.", await t.Act(old, "next", new { round = 1 }));
        Assert.Null(await t.Next());
        Assert.Equal(2, t.V.Round);
    }

    [Fact]
    public async Task DrawFails_StateUnchanged()
    {
        var t = new KarisikTable();
        t.Words.Fail = true;
        Assert.Equal("Kelime alınamadı, tekrar dene.", await t.Act(t.Host, "begin"));
        Assert.Equal("setup", t.V.Stage);

        t.Words.Fail = false;
        await t.Begin();
        t.TimeUp();
        t.Words.Fail = true;
        Assert.Equal("Kelime alınamadı, tekrar dene.", await t.Next());
        Assert.Equal(("roundOver", 1), (t.V.Stage, t.V.Round));
    }

    [Fact]
    public async Task LastWord_NextFinishes_WinnersShareTheTop()
    {
        var t = new KarisikTable(others: 2);
        await t.Begin();
        string[] answers = ["kalem", "pencere", "kütüphane", "deniz", "kelebek", "buzdolabı", "masa", "bardak", "yumurtacı"];
        for (var round = 1; round <= 10; round++)
        {
            if (round <= 2) Assert.Null(await t.Guess(t[round], answers[round - 1])); // p1 +5, p2 +7
            else t.TimeUp();
            Assert.False(t.Session.IsFinished);
            Assert.Null(await t.Next());
        }

        Assert.True(t.Session.IsFinished);
        var v = t.V;
        Assert.Equal("finished", v.Stage);
        Assert.Equal([t[2].Id], v.Winners);
        Assert.Equal("Oyun bitti.", await t.Guess(t[1], "kalem"));
    }

    [Fact]
    public async Task Pool_RunsOut_GameFinishes()
    {
        var t = new KarisikTable(words: ["kalem"]);
        await t.Begin();
        t.TimeUp();
        Assert.Null(await t.Next());
        Assert.Equal("finished", t.V.Stage);
        Assert.Equal([t.Host.Id, t[1].Id], t.V.Winners); // both 0: a tie
    }

    // ---------- who plays ----------

    [Fact]
    public async Task LateJoiner_Spectates_SeesTheFeed()
    {
        var t = new KarisikTable();
        await t.Begin();
        var late = t.Add("late");
        Assert.Null(await t.Guess(t[1], "kelam"));

        var v = t.View(late);
        Assert.False(v.IsPlayer);
        Assert.Single(v.Feed);
        Assert.Equal("Bu turda oynamıyorsun.", await t.Guess(late, "kalem"));
        Assert.DoesNotContain(v.Players, p => p.User.Id == late.Id);
    }

    [Fact]
    public async Task Disconnected_PlayerKeepsTotal_AndRoundStillTimesOut()
    {
        var t = new KarisikTable();
        await t.Begin();
        Assert.Null(await t.Guess(t[1], "kalem"));
        Assert.Null(await t.Next());
        t.SetConnected(t[1], false);
        t.SetConnected(t.Host, false);

        t.Time.Advance(TimeSpan.FromSeconds(45));
        Assert.True(t.Session.Tick());
        Assert.Equal("roundOver", t.V.Stage);
        Assert.Equal(5, Total(t, 1));
        Assert.False(t.V.Players.Single(p => p.User.Id == t[1].Id).Connected);
    }
}
