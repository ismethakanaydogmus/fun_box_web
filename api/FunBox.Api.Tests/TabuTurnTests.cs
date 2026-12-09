using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Games.Tabu;

namespace FunBox.Api.Tests;

/// <summary>Default table: host, p1 | p2, p3 (team 0 | team 1); extra players beyond the teams watch.</summary>
public class TabuTurnTests
{
    private static readonly string Mask = "✱✱✱✱✱";

    private static async Task<TabuTable> Game(int others = 3, int[]? sizes = null, object? settings = null, int cards = 100)
    {
        var t = new TabuTable(others, cards: cards);
        if (settings is not null) Assert.Null(await t.Act(t.Host, "settings", settings));
        await t.Begin(sizes ?? [2, 2]);
        return t;
    }

    private static UserDto NextNarrator(TabuTable t) => t.View(t.Host).Ready!.Narrator;

    private static async Task<UserDto> StartTurn(TabuTable t)
    {
        var n = NextNarrator(t);
        Assert.Null(await t.Act(n, "ready"));
        return n;
    }

    private static int Seq(TabuTable t) => t.View(t.Host).Turn!.Seq;

    /// <summary>A turn action at human pace: the card has been on screen for the minimum time.</summary>
    private static Task<string?> Press(TabuTable t, UserDto user, string action, object payload)
    {
        t.Time.Advance(TabuSession.MinCardTime);
        return t.Act(user, action, payload);
    }

    private static void TimeUp(TabuTable t, int seconds = 60)
    {
        t.Time.Advance(TimeSpan.FromSeconds(seconds));
        Assert.True(t.Session.Tick());
    }

    private static async Task PlayTurn(TabuTable t, int correct = 0)
    {
        var n = await StartTurn(t);
        for (var i = 0; i < correct; i++) Assert.Null(await Press(t, n, "correct", new { seq = Seq(t) }));
        TimeUp(t);
    }

    [Fact]
    public async Task TurnActions_BeforeBegin_Rejected()
    {
        var t = new TabuTable(3);
        Assert.Equal("Oyun henüz başlamadı.", await t.Act(t.Host, "ready"));
        Assert.Equal("Oyun henüz başlamadı.", await Press(t, t.Host, "correct", new { seq = 1 }));
    }

    [Fact]
    public async Task Ready_OnlyNextNarrator()
    {
        var t = await Game();
        Assert.True(t.View(t.Host).Ready!.IsMe);
        Assert.False(t.View(t[1]).Ready!.IsMe);
        Assert.Equal("Sıra sende değil.", await t.Act(t[1], "ready"));
        Assert.Equal("Şu an anlatım yok.", await Press(t, t.Host, "correct", new { seq = 1 }));

        Assert.Null(await t.Act(t.Host, "ready"));

        Assert.Equal("turn", t.View(t.Host).Stage);
        Assert.Equal(60_000, t.View(t.Host).Turn!.RemainingMs);
        Assert.Equal("Anlatım zaten sürüyor.", await t.Act(t.Host, "ready"));
    }

    [Fact]
    public async Task Ready_DrawsCardForPlayersInTheGame()
    {
        var t = await Game(others: 4);
        await StartTurn(t);

        Assert.Equal(new[] { t.Host.Id, t[1].Id, t[2].Id, t[3].Id }.Order(), t.Cards.Calls.Single().Order());
    }

    [Fact]
    public async Task Roles_SeeTheRightCard()
    {
        var t = await Game(others: 4);
        await StartTurn(t);

        var narrator = t.View(t.Host).Turn!;
        Assert.Equal(("narrator", "Kelime1"), (narrator.Role, narrator.Card!.Word));
        Assert.Equal(FakeTabuCards.Card(1).Forbidden, narrator.Card.Forbidden);
        Assert.Equal(("opponent", "Kelime1"), (t.View(t[2]).Turn!.Role, t.View(t[2]).Turn!.Card!.Word));
        var mate = t.View(t[1]).Turn!;
        Assert.Equal("teammate", mate.Role);
        Assert.Equal(Mask, mate.Card!.Word);
        Assert.Equal([Mask, Mask, Mask, Mask, Mask], mate.Card.Forbidden);
        Assert.DoesNotContain("Kelime1", JsonSerializer.Serialize(t.View(t[1])));
        Assert.DoesNotContain("Yasak1", JsonSerializer.Serialize(t.View(t[1])));
        var watcher = t.View(t[4]).Turn!;
        Assert.Equal("spectator", watcher.Role);
        Assert.Null(watcher.Card);
    }

    [Fact]
    public async Task Correct_AddsPoint_NextCard()
    {
        var t = await Game();
        await StartTurn(t);
        Assert.Equal("Bunu yalnızca anlatıcı yapabilir.", await Press(t, t[1], "correct", new { seq = 1 }));

        Assert.Null(await Press(t, t.Host, "correct", new { seq = 1 }));

        var v = t.View(t.Host);
        Assert.Equal(1, v.Teams[0].Score);
        Assert.Equal(("Kelime2", 2, 1), (v.Turn!.Card!.Word, v.Turn.Seq, v.Turn.Correct));
    }

    [Fact]
    public async Task Pass_LimitedPerTurn()
    {
        var t = await Game(settings: new { turnSeconds = 60, passes = 1, goal = "score", target = 30 });
        await StartTurn(t);

        Assert.Null(await Press(t, t.Host, "pass", new { seq = 1 }));
        Assert.Equal((0, 1), (t.View(t.Host).Turn!.PassesLeft, t.View(t.Host).Turn!.Passed));
        Assert.Equal("Pas hakkın bitti.", await Press(t, t.Host, "pass", new { seq = 2 }));
        Assert.Equal(0, t.View(t.Host).Teams[0].Score);
    }

    [Fact]
    public async Task Taboo_OnlyOpponents_MinusOne()
    {
        const string onlyOpponents = "Tabu'ya yalnızca rakip takım basabilir.";
        var t = await Game(others: 4);
        await StartTurn(t);
        Assert.Equal(onlyOpponents, await Press(t, t[1], "taboo", new { seq = 1 }));
        Assert.Equal(onlyOpponents, await Press(t, t.Host, "taboo", new { seq = 1 }));
        Assert.Equal(onlyOpponents, await Press(t, t[4], "taboo", new { seq = 1 }));

        Assert.Null(await Press(t, t[2], "taboo", new { seq = 1 }));

        var v = t.View(t.Host);
        Assert.Equal(-1, v.Teams[0].Score);
        Assert.Equal(("Kelime2", 1), (v.Turn!.Card!.Word, v.Turn.Taboo));
    }

    [Fact]
    public async Task Taboo_TwoPresses_SameCard_OnePenalty()
    {
        var t = await Game();
        await StartTurn(t);

        Assert.Null(await Press(t, t[2], "taboo", new { seq = 1 }));
        Assert.Null(await Press(t, t[3], "taboo", new { seq = 1 }));
        Assert.Null(await Press(t, t[2], "taboo", new { seq = 1 }));

        var v = t.View(t.Host);
        Assert.Equal(-1, v.Teams[0].Score);
        Assert.Equal((1, 2), (v.Turn!.Taboo, v.Turn.Seq));
    }

    [Fact]
    public async Task StaleCardSeq_IsIgnored()
    {
        var t = await Game();
        await StartTurn(t);

        Assert.Null(await Press(t, t.Host, "correct", new { seq = 1 }));
        Assert.Null(await Press(t, t.Host, "correct", new { seq = 1 }));
        Assert.Null(await Press(t, t.Host, "pass", new { seq = 7 }));
        Assert.Null(await Press(t, t.Host, "correct", new { }));

        var v = t.View(t.Host);
        Assert.Equal(1, v.Teams[0].Score);
        Assert.Equal((2, 1, 0), (v.Turn!.Seq, v.Turn.Correct, v.Turn.Passed));
    }

    [Fact]
    public async Task TimeUp_EndsTurn_SummaryListsCards_LastCardTimedOutWithoutPoints_NextTeamReady()
    {
        var t = await Game();
        await StartTurn(t);
        Assert.Null(await Press(t, t.Host, "correct", new { seq = 1 }));
        Assert.Null(await Press(t, t.Host, "pass", new { seq = 2 }));
        Assert.Null(await Press(t, t[2], "taboo", new { seq = 3 }));
        t.Time.Advance(TimeSpan.FromSeconds(59) - 3 * TabuSession.MinCardTime); // the three presses took 3 s
        Assert.False(t.Session.Tick());

        TimeUp(t, 1);

        var v = t.View(t[2]);
        Assert.Equal("ready", v.Stage);
        var last = v.Ready!.Last!;
        Assert.Equal(["Kelime1"], last.Correct);
        Assert.Equal(["Kelime2"], last.Passed);
        Assert.Equal(["Kelime3"], last.Taboo);
        Assert.Equal("Kelime4", last.TimedOut);
        Assert.Equal((0, 0, t.Host.Id), (last.Points, last.Team, last.Narrator.Id));
        Assert.Equal(0, v.Teams[0].Score);
        Assert.Equal((t[2].Id, 1, true), (v.Ready.Narrator.Id, v.Ready.Team, v.Ready.IsMe));
        Assert.Equal("Kelime4", t.View(t[1]).Ready!.Last!.TimedOut); // teammates learn the words once the turn is over
    }

    [Fact]
    public async Task NarratorRotatesWithinTeam()
    {
        var t = await Game();
        var order = new List<string>();
        for (var i = 0; i < 5; i++)
        {
            order.Add(NextNarrator(t).Username);
            await PlayTurn(t);
        }

        Assert.Equal(["host", "p2", "p1", "p3", "host"], order);
        Assert.Equal(3, t.Session.Round);
    }

    [Fact]
    public async Task NextNarrator_SkipsDisconnectedPlayers_TeamKeepsTheTurn_WrapsAround()
    {
        var t = await Game(others: 5, sizes: [3, 3]); // host, p1, p2 | p3, p4, p5
        await PlayTurn(t); // host
        await PlayTurn(t); // p3
        t.SetConnected(t[1], false);

        Assert.Equal("p2", NextNarrator(t).Username);
        await PlayTurn(t);
        await PlayTurn(t); // p4
        t.SetConnected(t[1], true);

        Assert.Equal("host", NextNarrator(t).Username);
    }

    [Fact]
    public async Task TeamWithNobodyConnected_IsSkippedAfterGrace()
    {
        var t = await Game();
        await PlayTurn(t);
        t.SetConnected(t[2], false);
        t.SetConnected(t[3], false);

        Assert.False(t.Session.Tick());
        t.Time.Advance(TabuSession.NarratorGrace - TimeSpan.FromSeconds(1));
        Assert.False(t.Session.Tick());
        Assert.Equal(1, t.View(t.Host).Ready!.Team);
        t.Time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(t.Session.Tick());

        Assert.Equal((0, "p1"), (t.View(t.Host).Ready!.Team, NextNarrator(t).Username));
        Assert.Equal(2, t.Session.Round);
    }

    [Fact]
    public async Task TeamReconnectingWithinGrace_KeepsItsTurn()
    {
        var t = await Game();
        await PlayTurn(t);
        t.SetConnected(t[2], false);
        t.SetConnected(t[3], false);
        Assert.False(t.Session.Tick());
        t.Time.Advance(TimeSpan.FromSeconds(20));
        t.SetConnected(t[2], true);
        Assert.False(t.Session.Tick());
        t.SetConnected(t[2], false);
        t.Time.Advance(TimeSpan.FromSeconds(20));

        Assert.False(t.Session.Tick());
        Assert.Equal(1, t.View(t.Host).Ready!.Team);
    }

    [Fact]
    public async Task DrawFailure_MidTurn_DoesNotCountTheCardTwice()
    {
        var t = await Game();
        await StartTurn(t);
        t.Cards.Fail = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => Press(t, t.Host, "correct", new { seq = 1 }));
        t.Cards.Fail = false;

        Assert.Null(await Press(t, t.Host, "correct", new { seq = 1 }));

        var v = t.View(t.Host);
        Assert.Equal((1, 1, "Kelime2"), (v.Teams[0].Score, v.Turn!.Correct, v.Turn.Card!.Word));
    }

    [Fact]
    public async Task DrawFailure_AtReady_LeavesTheTeamReady()
    {
        var t = await Game();
        t.Cards.Fail = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => t.Act(t.Host, "ready"));

        var v = t.View(t.Host);
        Assert.Null(v.Turn);
        Assert.Equal("host", v.Ready!.Narrator.Username);
    }

    [Fact]
    public async Task NarratorDisconnects_PausesUpTo30s_ThenTurnEnds()
    {
        var t = await Game();
        await StartTurn(t);
        t.Time.Advance(TimeSpan.FromSeconds(10));
        t.SetConnected(t.Host, false);

        var turn = t.View(t[2]).Turn!;
        Assert.Equal((true, 50_000), (turn.Paused, turn.RemainingMs));
        t.Time.Advance(TimeSpan.FromSeconds(29));
        Assert.False(t.Session.Tick());
        Assert.Equal(50_000, t.View(t[2]).Turn!.RemainingMs);

        TimeUp(t, 1);

        var ready = t.View(t[2]).Ready!;
        Assert.Equal(("Kelime1", "p2"), (ready.Last!.TimedOut, ready.Narrator.Username));
    }

    [Fact]
    public async Task WhilePaused_TabooIsRefused_NothingCounted()
    {
        var t = await Game();
        await StartTurn(t);
        t.SetConnected(t.Host, false);

        Assert.Equal("Anlatıcı bağlantı bekliyor.", await Press(t, t[2], "taboo", new { seq = Seq(t) }));

        var turn = t.View(t[2]).Turn!;
        Assert.Equal((0, 0), (turn.Taboo, t.View(t[2]).Teams[0].Score));
    }

    [Fact]
    public async Task NarratorReturns_ResumesWithRemainingTime()
    {
        var t = await Game();
        await StartTurn(t);
        t.Time.Advance(TimeSpan.FromSeconds(10));
        t.SetConnected(t.Host, false);
        t.Time.Advance(TimeSpan.FromSeconds(20));
        t.SetConnected(t.Host, true);

        var turn = t.View(t.Host).Turn!;
        Assert.Equal((false, 50_000), (turn.Paused, turn.RemainingMs));
        t.Time.Advance(TimeSpan.FromSeconds(49));
        Assert.False(t.Session.Tick());
        TimeUp(t, 1);
    }

    [Fact]
    public async Task ScoreGoal_FinishesAtEndOfRound_HighestWins()
    {
        var t = await Game(settings: new { turnSeconds = 60, passes = 3, goal = "score", target = 10 });
        await PlayTurn(t, correct: 10);
        Assert.False(t.Session.IsFinished); // the round isn't over yet: team 2 still gets its turn

        await PlayTurn(t, correct: 3);

        Assert.True(t.Session.IsFinished);
        var v = t.View(t[2]);
        Assert.Equal("finished", v.Stage);
        Assert.Equal([0], v.Finished!.Winners);
        Assert.Equal(3, v.Finished.Last!.Points);
        Assert.Equal("Oyun bitti.", await t.Act(t.Host, "ready"));
    }

    [Fact]
    public async Task ScoreGoal_TieIsADraw()
    {
        var t = await Game(settings: new { turnSeconds = 60, passes = 3, goal = "score", target = 10 });
        await PlayTurn(t, correct: 10);
        await PlayTurn(t, correct: 10);

        Assert.Equal([0, 1], t.View(t.Host).Finished!.Winners);
    }

    [Fact]
    public async Task RoundsGoal_FinishesAfterLastRound()
    {
        var t = await Game(settings: new { turnSeconds = 60, passes = 3, goal = "rounds", target = 2 });
        await PlayTurn(t, correct: 1);
        await PlayTurn(t);
        await PlayTurn(t);
        Assert.False(t.Session.IsFinished);

        await PlayTurn(t, correct: 2);

        Assert.Equal([1], t.View(t.Host).Finished!.Winners);
        Assert.Equal(2, t.Session.Round);
    }

    [Fact]
    public async Task Spectator_GetsNoCardAndNoSummary()
    {
        var t = await Game(others: 4, settings: new { turnSeconds = 60, passes = 3, goal = "rounds", target = 1 });
        var watcher = t[4];
        await PlayTurn(t, correct: 1);
        Assert.Null(t.View(watcher).Ready!.Last);
        await StartTurn(t);
        Assert.Null(t.View(watcher).Turn!.Card);
        TimeUp(t);

        Assert.Null(t.View(watcher).Finished!.Last);
        Assert.DoesNotContain("Kelime", JsonSerializer.Serialize(t.View(watcher)));
    }

    [Fact]
    public async Task CardsRunOut_GameEnds()
    {
        var t = await Game(cards: 2);
        await StartTurn(t);
        Assert.Null(await Press(t, t.Host, "correct", new { seq = 1 }));

        Assert.Null(await Press(t, t.Host, "correct", new { seq = 2 }));

        Assert.True(t.Session.IsFinished);
        Assert.Equal([0], t.View(t.Host).Finished!.Winners);
    }

    [Fact]
    public async Task ScriptedPresses_OnlyOnePerCardPerSecond()
    {
        var t = await Game();
        await StartTurn(t);
        t.Time.Advance(TabuSession.MinCardTime);

        for (var s = 1; s <= 50; s++) Assert.Null(await t.Act(t[2], "taboo", new { seq = s }));

        var v = t.View(t.Host);
        Assert.Equal((-1, 1, 2), (v.Teams[0].Score, v.Turn!.Taboo, v.Turn.Seq));
        t.Time.Advance(TabuSession.MinCardTime);
        Assert.Null(await t.Act(t[2], "taboo", new { seq = 2 }));
        Assert.Equal(-2, t.View(t.Host).Teams[0].Score);
    }
}
