using FunBox.Api.Games.KimDahaMuhtemel;

namespace FunBox.Api.Tests;

public class MuhtemelSessionTests
{
    [Fact]
    public async Task Settings_HostOnly_AndValidated()
    {
        var t = new MuhtemelTable();
        Assert.Equal("Bunu yalnızca oda sahibi yapabilir.", await t.Act(t[1], "settings", new { questions = 15, seconds = 15 }));
        Assert.Equal("Soru sayısı 10, 15 ya da 20 olmalı.", await t.Act(t.Host, "settings", new { questions = 12, seconds = 10 }));
        Assert.Equal("Süre 10, 15 ya da 20 sn olmalı.", await t.Act(t.Host, "settings", new { questions = 10, seconds = 30 }));
        Assert.Null(await t.Act(t.Host, "settings", new { questions = 20, seconds = 15 }));
        Assert.Equal(new MuhtemelSettings(20, 15), t.V.Settings);
        Assert.Equal(new MuhtemelSettings(20, 15), t.View(t[1]).Settings);
        Assert.Equal("setup", t.V.Stage);
    }

    [Fact]
    public async Task Settings_RememberedForNextGame()
    {
        var t = new MuhtemelTable();
        await t.Begin(new { questions = 15, seconds = 20 });
        Assert.Equal(new MuhtemelSettings(15, 20), t.Remembered);

        var next = new MuhtemelTable(remembered: t.Remembered);
        Assert.Equal(new MuhtemelSettings(15, 20), next.V.Settings);
        Assert.Equal(MuhtemelSettings.Default, new MuhtemelTable().V.Settings);
    }

    [Fact]
    public async Task Begin_NeedsThreeConnectedPlayers()
    {
        var t = new MuhtemelTable();
        t.SetConnected(t[2], false);
        Assert.Equal("En az 3 oyuncu gerekli.", await t.Act(t.Host, "begin"));
        Assert.Equal("setup", t.V.Stage);
        Assert.Equal("Bunu yalnızca oda sahibi yapabilir.", await t.Act(t[1], "begin"));
    }

    [Fact]
    public async Task Begin_DrawsAQuestion_StartsVoting()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        var v = t.V;
        Assert.Equal("voting", v.Stage);
        Assert.Equal(1, v.Round);
        Assert.Equal("Kim soru 1?", v.Question);
        Assert.Equal(10_000, v.RemainingMs);
        Assert.Equal(3, v.Players.Count);
        Assert.True(v.IsPlayer);
        Assert.Equal("Oyun başladı.", await t.Act(t.Host, "settings", new { questions = 10, seconds = 10 }));
    }

    [Fact]
    public async Task Vote_OnlyMineIsVisible()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        Assert.Null(await t.Vote(t.Host, t[1]));

        Assert.Equal(t[1].Id, t.V.MyVote);
        Assert.Null(t.View(t[1]).MyVote);
        Assert.Equal([t.Host.Id], t.View(t[1]).Voted);
        Assert.Equal([t.Host.Id], t.V.Voted);
        Assert.Null(t.View(t[1]).Result);
        Assert.Null(t.V.Result);
    }

    [Fact]
    public async Task Vote_CanChangeUntilTimeUp()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        Assert.Null(await t.Vote(t.Host, t[1]));
        Assert.Null(await t.Vote(t.Host, t[2]));
        Assert.Equal(t[2].Id, t.V.MyVote);
        Assert.Single(t.V.Voted);
    }

    [Fact]
    public async Task Vote_ForSelf_Allowed()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        Assert.Null(await t.Vote(t[1], t[1]));
        Assert.Equal(t[1].Id, t.View(t[1]).MyVote);
    }

    [Fact]
    public async Task Vote_Validation()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        var watcher = t.Add("watcher");
        Assert.Equal("Oyuncu bulunamadı.", await t.Act(t.Host, "vote", new { round = 1, target = Guid.NewGuid() }));
        Assert.Equal("Oyuncu bulunamadı.", await t.Act(t.Host, "vote", new { round = 1, target = "abc" }));
        Assert.Equal("Bu turda oynamıyorsun.", await t.Act(watcher, "vote", new { round = 1, target = t[1].Id }));
        Assert.Null(await t.Act(t.Host, "vote", new { round = 7, target = t[1].Id }));
        Assert.Null(t.V.MyVote);
    }

    [Fact]
    public async Task TimeUp_TickClosesVoting()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        Assert.Null(await t.Vote(t.Host, t[1]));
        t.Time.Advance(TimeSpan.FromSeconds(9));
        Assert.False(t.Session.Tick());
        Assert.Equal(1_000, t.V.RemainingMs);
        t.Time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(t.Session.Tick());

        var v = t.View(t[2]);
        Assert.Equal("result", v.Stage);
        Assert.Equal(0, v.RemainingMs);
        Assert.Contains(v.Result!.Votes, r => r.Voter == t.Host.Id && r.Target == t[1].Id);
        Assert.Contains(v.Result!.Votes, r => r.Voter == t[2].Id && r.Target == null);
        Assert.Equal(3, v.Result!.Votes.Count);
    }

    [Fact]
    public async Task LateVote_ClosesVoting_AndTheNextTickBroadcastsIt()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        t.Time.Advance(TimeSpan.FromSeconds(10));
        Assert.Equal("Süre doldu.", await t.Act(t.Host, "vote", new { round = 1, target = t[1].Id }));
        Assert.Equal("result", t.V.Stage);
        Assert.True(t.Session.Tick());
        Assert.False(t.Session.Tick());
    }

    [Fact]
    public async Task AllConnectedVoted_ClosesEarly_DisconnectedNotAwaited()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        Assert.Null(await t.Vote(t[2], t.Host));
        t.SetConnected(t[2], false);
        Assert.Null(await t.Vote(t.Host, t[1]));
        Assert.Equal("voting", t.V.Stage);
        Assert.Null(await t.Vote(t[1], t.Host));

        Assert.Equal("result", t.V.Stage);
        Assert.Contains(t.V.Result!.Votes, r => r.Voter == t[2].Id && r.Target == t.Host.Id);
    }

    [Fact]
    public async Task Disconnect_OfTheLastNonVoter_ClosesOnNextTick()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        Assert.Null(await t.Vote(t.Host, t[1]));
        Assert.Null(await t.Vote(t[1], t.Host));
        t.SetConnected(t[2], false);

        Assert.True(t.Session.Tick());
        Assert.Equal("result", t.V.Stage);
    }

    [Fact]
    public async Task Vote_SurvivesReconnect()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        Assert.Null(await t.Vote(t[1], t[2]));
        t.SetConnected(t[1], false);
        t.SetConnected(t[1], true);
        Assert.Equal(t[2].Id, t.View(t[1]).MyVote);
    }

    [Fact]
    public async Task Next_FollowsCurrentHost()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        Assert.Equal("Şu an sonraki soru yok.", await t.Next());
        await t.Round((0, 1), (1, 0));

        var old = t.Host;
        t.Host = t[1];
        Assert.Equal("Bunu yalnızca oda sahibi yapabilir.", await t.Act(old, "next"));
        Assert.Null(await t.Next());

        var v = t.V;
        Assert.Equal("voting", v.Stage);
        Assert.Equal(2, v.Round);
        Assert.Equal("Kim soru 2?", v.Question);
        Assert.Empty(v.Voted);
        Assert.Null(v.MyVote);
        Assert.Null(v.Result);
    }

    [Fact]
    public async Task Next_ForAnEarlierRound_IsIgnored()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        await t.Round();
        Assert.Null(await t.Next());
        await t.Round();

        Assert.Null(await t.Act(t.Host, "next", new { round = 1 }));
        Assert.Null(await t.Act(t.Host, "next"));
        Assert.Equal("result", t.V.Stage);
        Assert.Equal(2, t.V.Round);
    }

    [Fact]
    public async Task Begin_WithAnEmptyPool_StaysInSetup()
    {
        var t = new MuhtemelTable(questions: 0);
        Assert.Equal("Soru bulunamadı.", await t.Act(t.Host, "begin"));
        Assert.Equal("setup", t.V.Stage);
        Assert.False(t.Session.IsFinished);
        Assert.False(t.V.IsPlayer);
    }

    [Fact]
    public async Task MissingPayloads_AreRefused_NotThrown()
    {
        var t = new MuhtemelTable();
        var none = System.Text.Json.JsonSerializer.SerializeToElement<object?>(null);
        Assert.Equal("Soru sayısı 10, 15 ya da 20 olmalı.", await t.Session.HandleAsync(t.Host.Id, "settings", none));
        await t.Begin();
        Assert.Null(await t.Session.HandleAsync(t[1].Id, "vote", none));
        Assert.Null(await t.Session.HandleAsync(t.Host.Id, "next", none));
        Assert.Null(await t.Session.HandleAsync(t[1].Id, "vote", default));
        Assert.Equal("voting", t.V.Stage);
        Assert.Empty(t.V.Voted);
    }

    [Fact]
    public async Task Questions_NeverRepeatInAGame()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        var seen = new HashSet<string>();
        for (var i = 0; i < 10; i++)
        {
            Assert.True(seen.Add(t.V.Question!));
            await t.Round();
            Assert.Null(await t.Next());
        }
        Assert.Equal(10, seen.Count);
    }

    [Fact]
    public async Task DrawFails_StateUnchanged()
    {
        var t = new MuhtemelTable();
        t.Questions.Fail = true;
        Assert.Equal("Soru alınamadı, tekrar dene.", await t.Act(t.Host, "begin"));
        Assert.Equal("setup", t.V.Stage);
        Assert.False(t.V.IsPlayer);

        t.Questions.Fail = false;
        await t.Begin();
        await t.Round();
        t.Questions.Fail = true;
        Assert.Equal("Soru alınamadı, tekrar dene.", await t.Next());
        Assert.Equal("result", t.V.Stage);
        Assert.Equal(1, t.V.Round);
    }

    [Fact]
    public async Task LastQuestion_NextFinishesTheGame()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        for (var i = 0; i < 9; i++)
        {
            await t.Round();
            Assert.Null(await t.Next());
        }
        await t.Round();
        Assert.False(t.Session.IsFinished);
        Assert.Null(await t.Next());
        Assert.True(t.Session.IsFinished);
        Assert.Equal("finished", t.V.Stage);
        Assert.Equal(10, t.V.Round);
    }

    [Fact]
    public async Task LateJoiner_Spectates()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        var late = t.Add("late");
        Assert.False(t.View(late).IsPlayer);
        Assert.Equal(3, t.View(late).Players.Count);
        Assert.Equal("Bu turda oynamıyorsun.", await t.Vote(late, t[1]));
        Assert.Equal("Oyuncu bulunamadı.", await t.Vote(t.Host, late));
    }
}
