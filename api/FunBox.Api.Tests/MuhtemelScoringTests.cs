using FunBox.Api.Games.KimDahaMuhtemel;

namespace FunBox.Api.Tests;

public class MuhtemelScoringTests
{
    private static int Points(MuhtemelTable t, int i) => t.V.Players.Single(p => p.User.Id == t[i].Id).RoundPoints;
    private static int Total(MuhtemelTable t, int i) => t.V.Players.Single(p => p.User.Id == t[i].Id).Total;

    [Fact]
    public async Task SpecExample()
    {
        // 0 Ali, 1 Berk, 2 Can, 3 Deniz, 4 Ece
        var t = new MuhtemelTable(4);
        await t.Begin();
        await t.Round((0, 2), (1, 2), (2, 2), (3, 0), (4, 1));

        var r = t.V.Result!;
        Assert.Equal([new Tally(t[2].Id, 2), new Tally(t[0].Id, 1), new Tally(t[1].Id, 1)], r.Tally);
        Assert.Equal([t[2].Id], r.Top);
        Assert.Equal([1, 1, 3, 0, 0], Enumerable.Range(0, 5).Select(i => Points(t, i)));
        Assert.Equal(3, r.Votes.Single(v => v.Voter == t[2].Id).Points);
        Assert.Equal(t[2].Id, r.Votes.Single(v => v.Voter == t[2].Id).Target);
    }

    [Fact]
    public async Task ThreePlayers_AllPickTheSameOne_IncludingThemselves()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        await t.Round((0, 0), (1, 0), (2, 0));

        Assert.Equal([new Tally(t[0].Id, 2)], t.V.Result!.Tally);
        Assert.Equal([t[0].Id], t.V.Result!.Top);
        Assert.Equal([3, 1, 1], Enumerable.Range(0, 3).Select(i => Points(t, i)));
    }

    [Fact]
    public async Task SelfVotes_NeverCountTowardTop()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        await t.Round((0, 0), (1, 1), (2, 2));

        Assert.Empty(t.V.Result!.Tally);
        Assert.Empty(t.V.Result!.Top);
        Assert.All(t.V.Players, p => Assert.Equal(0, p.RoundPoints));
    }

    [Fact]
    public async Task SelfVote_IsACorrectGuess_WhenOthersAgree()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        await t.Round((0, 0), (1, 0), (2, 1));

        Assert.Equal([new Tally(t[0].Id, 1), new Tally(t[1].Id, 1)], t.V.Result!.Tally);
        // Ali has 1 vote from others (Berk), Berk has 1 (Can): a tie, both top.
        Assert.Equal([t[0].Id, t[1].Id], t.V.Result!.Top);
        Assert.Equal([3, 3, 1], Enumerable.Range(0, 3).Select(i => Points(t, i)));
    }

    [Fact]
    public async Task SelfVote_CannotBreakATie()
    {
        // 0→0 (self), 1→0, 2→3, 3→2 : Ali 1 from others, Can 1, Deniz 1 → three-way tie; Ali's own vote doesn't lift him.
        var t = new MuhtemelTable(3);
        await t.Begin();
        await t.Round((0, 0), (1, 0), (2, 3), (3, 2));

        Assert.Equal([t[0].Id, t[2].Id, t[3].Id], t.V.Result!.Top);
        Assert.Equal(1, t.V.Result!.Tally.Single(x => x.User == t[0].Id).Votes);
    }

    [Fact]
    public async Task Tie_AllTopGetTwo_AndTheirVotersGetOne()
    {
        var t = new MuhtemelTable(3);
        await t.Begin();
        await t.Round((0, 1), (1, 0), (2, 3), (3, 2));

        Assert.Equal(4, t.V.Result!.Top.Count);
        Assert.All(t.V.Players, p => Assert.Equal(3, p.RoundPoints));
    }

    [Fact]
    public async Task NoVote_GetsNoGuessPoint_ButCanBeTop()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        await t.Round((1, 0), (2, 0));

        Assert.Equal([t[0].Id], t.V.Result!.Top);
        Assert.Equal([2, 1, 1], Enumerable.Range(0, 3).Select(i => Points(t, i)));
        Assert.Null(t.V.Result!.Votes.Single(v => v.Voter == t[0].Id).Target);
    }

    [Fact]
    public async Task Totals_AccumulateAcrossRounds()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        await t.Round((1, 0), (2, 0), (0, 1));          // Ali +2, Berk +1, Can +1
        Assert.Null(await t.Next());
        Assert.All(t.V.Players, p => Assert.Equal(0, p.RoundPoints));
        await t.Round((0, 2), (1, 2), (2, 1));          // Can +2, Ali +1, Berk +1

        Assert.Equal([3, 2, 3], Enumerable.Range(0, 3).Select(i => Total(t, i)));
        Assert.Equal([1, 1, 2], Enumerable.Range(0, 3).Select(i => Points(t, i)));
    }

    [Fact]
    public async Task Finished_WinnersShareTheMax_AndMostLikelyCountsReceivedVotes()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        await t.Round((1, 0), (2, 0), (0, 0));          // Ali +3, Berk +1, Can +1; Ali received 2
        for (var i = 1; i < 10; i++)
        {
            Assert.Null(await t.Next());
            await t.Round((0, 1), (1, 0), (2, 2));      // Ali 1, Berk 1 from others → both top: Ali +3, Berk +3, Can 0
        }
        Assert.Empty(t.V.Winners);
        Assert.Null(await t.Next());

        Assert.Equal("finished", t.V.Stage);
        Assert.Equal([t[0].Id], t.V.Winners);           // Ali 30, Berk 28, Can 1
        Assert.Equal([new MostLikely(t[0].Id, 11)], t.V.MostLikely);
        Assert.NotNull(t.V.Result);
    }

    [Fact]
    public async Task Finished_TieForTheWin_ListsEveryone()
    {
        var t = new MuhtemelTable();
        await t.Begin(new { questions = 10, seconds = 10 });
        for (var i = 0; i < 10; i++)
        {
            if (i > 0) Assert.Null(await t.Next());
            await t.Round((0, 0), (1, 1), (2, 2));
        }
        Assert.Null(await t.Next());

        Assert.Equal([t[0].Id, t[1].Id, t[2].Id], t.V.Winners);
    }

    [Fact]
    public async Task MostLikely_EmptyWhenNobodyGotAVoteFromOthers()
    {
        var t = new MuhtemelTable();
        await t.Begin();
        for (var i = 0; i < 10; i++)
        {
            if (i > 0) Assert.Null(await t.Next());
            await t.Round((0, 0));
        }
        Assert.Null(await t.Next());

        Assert.Empty(t.V.MostLikely);
    }
}
