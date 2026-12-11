using FunBox.Api.Common;

namespace FunBox.Api.Tests;

public class TombalaDrawingTests
{
    /// <summary>A table whose draw order is filled in once the cards are known: the given numbers first, then the rest.</summary>
    private sealed class Game
    {
        private readonly int[] _order = new int[90];
        public TombalaTable T { get; }
        public UserDto A { get; }
        public UserDto B { get; }

        public Game()
        {
            T = new TombalaTable(_order);
            A = T.Add("a");
            B = T.Add("b");
        }

        public int[] Row(UserDto u, int row, int card = 0) => T.View(u).MyCards[card].RowNumbers(row);
        public int[] All(UserDto u, int card = 0) => T.View(u).MyCards[card].Numbers.ToArray();

        public async Task Begin(params int[] first)
        {
            var rest = Enumerable.Range(1, 90).Except(first);
            first.Distinct().Concat(rest).ToArray().CopyTo(_order, 0);
            Assert.Null(await T.Act(T.Host, "begin"));
        }

        public async Task Draw(int times = 1)
        {
            for (var i = 0; i < times; i++)
            {
                T.Time.Advance(TimeSpan.FromSeconds(3));
                Assert.Null(await T.Act(T.Host, "draw"));
            }
        }

        public async Task Mark(UserDto u, IEnumerable<int> numbers, int card = 0)
        {
            foreach (var n in numbers) Assert.Null(await T.Act(u, "mark", new { card, number = n }));
        }

        public TombalaDrawStateView D(UserDto u) => new(T.View(u).Drawing!);
    }

    private sealed record TombalaDrawStateView(FunBox.Api.Games.Tombala.TombalaDrawState S)
    {
        public List<int> Claimable => S.Claimable;
    }

    private static async Task<Game> Started(bool bothCards = true)
    {
        var g = new Game();
        await g.T.Act(g.A, "addCard");
        if (bothCards) await g.T.Act(g.B, "addCard");
        return g;
    }

    [Fact]
    public async Task DrawActions_DuringSetup_Rejected()
    {
        var g = await Started();
        Assert.Equal("Çekiliş henüz başlamadı.", await g.T.Act(g.T.Host, "draw"));
        Assert.Equal("Çekiliş henüz başlamadı.", await g.T.Act(g.A, "mark", new { card = 0, number = 1 }));
    }

    [Fact]
    public async Task Draw_NonHost_Rejected()
    {
        var g = await Started();
        await g.Begin();
        Assert.Equal("Sayıyı yalnızca oda sahibi çeker.", await g.T.Act(g.A, "draw"));
    }

    [Fact]
    public async Task Draw_WithinThreeSeconds_Rejected_ThenAllowed()
    {
        var g = await Started();
        await g.Begin();
        Assert.Null(await g.T.Act(g.T.Host, "draw"));

        g.T.Time.Advance(TimeSpan.FromMilliseconds(2900));
        Assert.Equal("Herkes işaretlesin, biraz bekle.", await g.T.Act(g.T.Host, "draw"));
        Assert.InRange(g.T.View(g.A).Drawing!.DrawCooldownMs, 1, 100);

        g.T.Time.Advance(TimeSpan.FromMilliseconds(100));
        Assert.Null(await g.T.Act(g.T.Host, "draw"));
        Assert.Equal(2, g.T.View(g.A).Drawing!.Drawn.Count);
    }

    [Fact]
    public async Task Draw_NeverRepeats_AllNinety()
    {
        var t = new TombalaTable(); // real shuffle
        var a = t.Add("a");
        await t.Act(a, "addCard");
        await t.Act(t.Add("b"), "addCard");
        await t.Act(t.Host, "begin");
        for (var i = 0; i < 90; i++)
        {
            t.Time.Advance(TimeSpan.FromSeconds(3));
            Assert.Null(await t.Act(t.Host, "draw"));
        }

        Assert.Equal(Enumerable.Range(1, 90), t.View(a).Drawing!.Drawn.Order());
    }

    [Fact]
    public async Task Draw_AfterAllNumbers_NextDrawShowsResults()
    {
        var g = await Started();
        await g.Begin();
        await g.Draw(90);

        Assert.Equal("Herkes işaretlesin, biraz bekle.", await g.T.Act(g.T.Host, "draw"));
        Assert.False(g.T.Session.IsFinished);

        g.T.Time.Advance(TimeSpan.FromSeconds(3));
        Assert.Null(await g.T.Act(g.T.Host, "draw"));
        Assert.True(g.T.Session.IsFinished);
    }

    [Fact]
    public async Task Mark_UndrawnOrNotOnCard_Rejected()
    {
        var g = await Started();
        var mine = g.All(g.A);
        var notMine = Enumerable.Range(1, 90).First(n => !mine.Contains(n));
        await g.Begin(notMine, mine[0]);
        await g.Draw();

        Assert.Equal("Bu sayı kartında yok.", await g.T.Act(g.A, "mark", new { card = 0, number = notMine }));
        Assert.Equal("Bu sayı henüz çekilmedi.", await g.T.Act(g.A, "mark", new { card = 0, number = mine[0] }));
        Assert.Equal("Kart bulunamadı.", await g.T.Act(g.A, "mark", new { card = 1, number = mine[0] }));
        Assert.Equal("Kart bulunamadı.", await g.T.Act(g.A, "mark", new { card = "0", number = mine[0] }));
        Assert.Equal("Bu sayı kartında yok.", await g.T.Act(g.A, "mark", new { card = 0, number = true }));
        Assert.Empty(g.T.View(g.A).Drawing!.MyCards[0].Marked);
    }

    [Fact]
    public async Task Unmark_RemovesMark()
    {
        var g = await Started();
        var n = g.All(g.A)[0];
        await g.Begin(n);
        await g.Draw();
        await g.Mark(g.A, [n]);
        Assert.Equal([n], g.T.View(g.A).Drawing!.MyCards[0].Marked);

        Assert.Null(await g.T.Act(g.A, "unmark", new { card = 0, number = n }));

        Assert.Empty(g.T.View(g.A).Drawing!.MyCards[0].Marked);
    }

    [Fact]
    public async Task LateMark_StillCounts()
    {
        var g = await Started();
        var row = g.Row(g.A, 0);
        await g.Begin(row);
        await g.Draw(10); // the row's numbers plus five more

        await g.Mark(g.A, row);

        Assert.Equal([1], g.D(g.A).Claimable);
    }

    [Fact]
    public async Task FirstRow_MakesStageOneClaimable_AndLocksDrawFor15s()
    {
        var g = await Started();
        var row = g.Row(g.A, 0);
        await g.Begin(row);
        await g.Draw(5);
        g.T.Time.Advance(TimeSpan.FromSeconds(3));
        await g.Mark(g.A, row);

        g.T.Time.Advance(TimeSpan.FromSeconds(14));
        Assert.Equal("Biri çinko yapmak üzere, biraz bekle.", await g.T.Act(g.T.Host, "draw"));
        Assert.InRange(g.T.View(g.T.Host).Drawing!.DrawBlockedMs, 900, 1000);

        g.T.Time.Advance(TimeSpan.FromSeconds(1));
        Assert.Null(await g.T.Act(g.T.Host, "draw"));
        Assert.Equal([1], g.D(g.A).Claimable); // the button stays, it just no longer holds the draw
    }

    [Fact]
    public async Task Lock_NotRenewed_ByUnmarkRemark()
    {
        var g = await Started();
        var row = g.Row(g.A, 0);
        await g.Begin(row);
        await g.Draw(5);
        await g.Mark(g.A, row);

        g.T.Time.Advance(TimeSpan.FromSeconds(10));
        Assert.Null(await g.T.Act(g.A, "unmark", new { card = 0, number = row[0] }));
        await g.Mark(g.A, [row[0]]);
        g.T.Time.Advance(TimeSpan.FromSeconds(5));

        Assert.Null(await g.T.Act(g.T.Host, "draw"));
    }

    [Fact]
    public async Task Claim_StageOne_RecordsWinnerWithCard()
    {
        var g = await Started();
        var row = g.Row(g.A, 0);
        await g.Begin(row);
        await g.Draw(5);
        await g.Mark(g.A, row);

        Assert.Null(await g.T.Act(g.A, "claim"));

        var w = Assert.Single(g.T.View(g.B).Drawing!.Winners);
        Assert.Equal((1, g.A.Id, 0), (w.Stage, w.User.Id, w.CardIndex));
        Assert.Equal(row.Order(), w.Card.Marked.Order());
        Assert.Empty(g.D(g.A).Claimable);
        g.T.Time.Advance(TimeSpan.FromSeconds(3));
        Assert.Null(await g.T.Act(g.T.Host, "draw")); // a claimed lock no longer holds the draw
    }

    [Fact]
    public async Task Claim_Twice_RecordsOnce()
    {
        var g = await Started();
        var row = g.Row(g.A, 0);
        await g.Begin(row);
        await g.Draw(5);
        await g.Mark(g.A, row);
        await g.T.Act(g.A, "claim");

        Assert.Equal("Çinko yok.", await g.T.Act(g.A, "claim"));
        Assert.Single(g.T.View(g.A).Drawing!.Winners);
    }

    [Fact]
    public async Task SameInterval_TwoPlayers_BothWin()
    {
        var g = await Started();
        var (ra, rb) = (g.Row(g.A, 0), g.Row(g.B, 0));
        await g.Begin([.. ra, .. rb]);
        await g.Draw(ra.Union(rb).Count());
        await g.Mark(g.A, ra);
        Assert.Null(await g.T.Act(g.A, "claim"));

        await g.Mark(g.B, rb); // same interval: no new number drawn since A's claim
        Assert.Equal([1], g.D(g.B).Claimable);
        Assert.Null(await g.T.Act(g.B, "claim"));

        Assert.Equal([g.A.Id, g.B.Id], g.T.View(g.A).Drawing!.Winners.Select(w => w.User.Id));
    }

    [Fact]
    public async Task AfterNextDraw_StageClosed_NoButton()
    {
        var g = await Started();
        var (ra, rb) = (g.Row(g.A, 0), g.Row(g.B, 0));
        await g.Begin([.. ra, .. rb]);
        await g.Draw(ra.Union(rb).Count());
        await g.Mark(g.A, ra);
        await g.T.Act(g.A, "claim");
        await g.Draw();

        await g.Mark(g.B, rb);

        Assert.Empty(g.D(g.B).Claimable);
        Assert.Equal("Çinko yok.", await g.T.Act(g.B, "claim"));
    }

    [Fact]
    public async Task SkipStages_ClaimsAllSatisfied()
    {
        var g = await Started();
        var two = g.Row(g.A, 0).Concat(g.Row(g.A, 1)).ToArray();
        await g.Begin(two);
        await g.Draw(10);
        await g.Mark(g.A, two);

        Assert.Equal([1, 2], g.D(g.A).Claimable);
        Assert.Null(await g.T.Act(g.A, "claim"));
        Assert.Equal([1, 2], g.T.View(g.A).Drawing!.Winners.Select(w => w.Stage));
    }

    [Fact]
    public async Task Tombala_ThenDraw_FinishesGame()
    {
        var g = await Started();
        var all = g.All(g.A);
        await g.Begin(all);
        await g.Draw(15);
        await g.Mark(g.A, all);
        Assert.Equal([1, 2, 3], g.D(g.A).Claimable);
        Assert.Null(await g.T.Act(g.A, "claim"));
        Assert.True(g.T.View(g.A).Drawing!.TombalaWon);
        Assert.False(g.T.Session.IsFinished);

        g.T.Time.Advance(TimeSpan.FromSeconds(3));
        Assert.Null(await g.T.Act(g.T.Host, "draw"));

        Assert.True(g.T.Session.IsFinished);
        Assert.Equal(15, g.T.View(g.A).Drawing!.Drawn.Count);
        Assert.Equal("Oyun bitti.", await g.T.Act(g.B, "claim"));
    }

    [Fact]
    public async Task Draw_FollowsCurrentHost()
    {
        var g = await Started();
        await g.Begin();
        var oldHost = g.T.Host;
        g.T.Host = g.A;

        Assert.Equal("Sayıyı yalnızca oda sahibi çeker.", await g.T.Act(oldHost, "draw"));
        Assert.Null(await g.T.Act(g.A, "draw"));
        Assert.True(g.T.View(g.A).IsHost);
    }

    [Fact]
    public async Task Spectator_NotParticipant_NoCards()
    {
        var g = await Started(bothCards: false);
        await g.T.Act(g.T.Host, "addCard");
        await g.Begin();
        var late = g.T.Add("late");

        var d = g.T.View(late).Drawing!;
        Assert.False(d.Participant);
        Assert.Empty(d.MyCards);
        Assert.Equal("Bu oyunda kartın yok.", await g.T.Act(late, "claim"));
        Assert.Equal("Bu oyunda kartın yok.", await g.T.Act(g.B, "mark", new { card = 0, number = 1 }));
    }
}
