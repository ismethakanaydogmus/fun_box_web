using FunBox.Api.Games.SonKart;

namespace FunBox.Api.Tests;

public class SonKartSessionTests
{
    static string[][] H(params string[][] hands) => hands;

    // Host: seven Çuha cards played one by one on a Çuha 5; the other player draws a 9 (never playable) between them.
    static readonly string[] HostRun = ["c1", "c2", "c3", "c4", "c6", "c7", "c8"];
    static readonly string[] Loser = ["k7", "k-atla", "renk", "h1", "h1", "h2", "h2"]; // 7 + 10 + 25 + 1 + 1 + 2 + 2 = 48
    static readonly string[] Nines = ["m9", "m9", "h9", "h9", "k9", "k9"]; // 54

    /// <summary>Plays every card of <paramref name="run"/> for <paramref name="winner"/>; the other draws in between.</summary>
    static async Task Empty(SonKartTable t, Api.Common.UserDto winner, Api.Common.UserDto other, string[] run, bool otherFirst = false)
    {
        if (otherFirst) Assert.Null(await t.Draw(other));
        for (var i = 0; i < run.Length; i++)
        {
            Assert.Null(await t.Play(winner, run[i], color: "cuha"));
            if (i < run.Length - 1) Assert.Null(await t.Draw(other));
        }
    }

    /// <summary>Host and p1 trade Çuha cards until the host holds c7 and c8.</summary>
    static async Task<SonKartTable> HostDownToTwo(params string[] drawTop)
    {
        var t = new SonKartTable();
        t.Deal("c5", H(["c1", "c2", "c3", "c4", "c6", "c7", "c8"], ["c1", "c2", "c3", "c4", "c6"]), drawTop);
        Assert.Null(await t.Begin());
        foreach (var c in new[] { "c1", "c2", "c3", "c4", "c6" })
        {
            Assert.Null(await t.Play(t.Host, c));
            Assert.Null(await t.Play(t[1], c));
        }
        Assert.Equal(2, t.Count(t.Host));
        return t;
    }

    // ---------- setup ----------

    [Fact]
    public async Task Settings_HostOnly_ValidValues()
    {
        var t = new SonKartTable();
        Assert.Equal("Oyun sonu tek el, 200, 300 ya da 500 olmalı.", await t.Act(t.Host, "settings", new { target = 250, stacking = true }));
        Assert.Equal("Bunu yalnızca oda sahibi yapabilir.", await t.Act(t[1], "settings", new { target = 200, stacking = false }));
        Assert.Equal(new SonKartSettings(300, true), t.V.Settings);
        Assert.Null(await t.Act(t.Host, "settings", new { target = 200, stacking = false }));
        Assert.Equal(new SonKartSettings(200, false), t.V.Settings);
        Assert.Null(await t.Begin());
        Assert.Equal(new SonKartSettings(200, false), t.Remembered);
        Assert.Equal("Oyun başladı.", await t.Act(t.Host, "settings", new { target = 300, stacking = true }));
    }

    [Fact]
    public async Task Seat_LimitsToTen()
    {
        var t = new SonKartTable(others: 11);
        Assert.Equal(12, t.V.Candidates.Count);
        Assert.Equal(t.Players.Take(10).Select(p => p.User.Id), t.V.Seats.Select(s => s.User.Id));
        Assert.Equal("Bunu yalnızca oda sahibi yapabilir.", await t.Act(t[1], "seat", new { user = t[1].Id, seated = false }));
        Assert.Null(await t.Act(t.Host, "seat", new { user = t[1].Id, seated = false }));
        Assert.Null(await t.Act(t.Host, "seat", new { user = t[11].Id, seated = true }));
        Assert.Contains(t.V.Seats, s => s.User.Id == t[11].Id);
        Assert.DoesNotContain(t.V.Seats, s => s.User.Id == t[1].Id);
        Assert.Null(await t.Begin());
        Assert.False(t.View(t[1]).IsPlayer);
        Assert.True(t.View(t[11]).IsPlayer);
    }

    [Fact]
    public async Task Seat_FreedSeatFillsFromTheRoom()
    {
        var t = new SonKartTable(others: 10);
        Assert.DoesNotContain(t.V.Seats, s => s.User.Id == t[10].Id);
        t.SetConnected(t[3], false);
        Assert.Equal(10, t.V.Seats.Count);
        Assert.Contains(t.V.Seats, s => s.User.Id == t[10].Id);
    }

    [Fact]
    public async Task Seat_NeverMoreThanTen_AfterReconnects()
    {
        var t = new SonKartTable(others: 10);
        Assert.Equal(10, t.V.Seats.Count);
        t.SetConnected(t[1], false);
        t.Add("yeni");
        Assert.Equal(10, t.V.Seats.Count);
        t.SetConnected(t[1], true);
        Assert.Equal(10, t.V.Seats.Count);
        Assert.Null(await t.Begin());
        Assert.Equal(10, t.V.Seats.Count);
    }

    [Fact]
    public async Task Seat_OnlyTenChosenByTheHost()
    {
        var t = new SonKartTable(others: 11);
        for (var i = 1; i <= 9; i++) Assert.Null(await t.Act(t.Host, "seat", new { user = t[i + 2].Id, seated = true }));
        Assert.Null(await t.Act(t.Host, "seat", new { user = t.Host.Id, seated = true }));
        Assert.Equal("En fazla 10 oyuncu oturabilir.", await t.Act(t.Host, "seat", new { user = t[1].Id, seated = true }));
        Assert.DoesNotContain(t.V.Seats, s => s.User.Id == t[1].Id || s.User.Id == t[2].Id);
    }

    [Fact]
    public async Task Begin_NeedsTwo()
    {
        var t = new SonKartTable();
        t.SetConnected(t[1], false);
        Assert.Equal("En az 2 oyuncu gerekli.", await t.Begin());
        Assert.Equal("Oyun başlamadı.", await t.Draw(t.Host));
    }

    [Fact]
    public async Task Begin_Deals7_OpensANumber_HostStarts()
    {
        var t = new SonKartTable();
        t.Deal("c5", H([], []));
        Assert.Null(await t.Begin());
        var v = t.V;
        Assert.Equal("playing", v.Stage);
        Assert.Equal(1, v.HandNo);
        Assert.Equal((7, 7), (t.Count(t.Host), t.Count(t[1])));
        Assert.True(SonKartTable.Matches(v.Top!, "c5"));
        Assert.Empty(v.Under);
        Assert.Equal("cuha", v.Color);
        Assert.Equal(t.Host.Id, v.TurnUser);
        Assert.Equal(104 - 14 - 1, v.DrawPile);
        Assert.Equal(45_000, v.RemainingMs);
        Assert.Equal(1, v.Direction);
    }

    [Fact]
    public async Task Opening_Wild_IsReturnedAndRedrawn()
    {
        var t = new SonKartTable();
        t.Deal("renk", H([], []), "c5");
        Assert.Null(await t.Begin());
        Assert.True(SonKartTable.Matches(t.V.Top!, "c5"));
        Assert.Equal(104 - 14 - 1, t.V.DrawPile);
    }

    [Fact]
    public async Task Opening_Atla_SkipsFirst()
    {
        var t = new SonKartTable(others: 2);
        t.Deal("c-atla", H([], [], []));
        Assert.Null(await t.Begin());
        Assert.Equal(t[1].Id, t.V.TurnUser);
    }

    [Fact]
    public async Task Opening_Don_ReversesButFirstStarts()
    {
        var t = new SonKartTable(others: 2);
        t.Deal("c-don", H(["c7"], [], []));
        Assert.Null(await t.Begin());
        Assert.Equal((t.Host.Id, -1), (t.V.TurnUser!.Value, t.V.Direction));
        Assert.Null(await t.Play(t.Host, "c7"));
        Assert.Equal(t[2].Id, t.V.TurnUser);
    }

    [Fact]
    public async Task Opening_Plus2_FirstOwes2()
    {
        var t = new SonKartTable();
        t.Deal("c+2", H([], []));
        Assert.Null(await t.Begin());
        Assert.Equal((2, t.Host.Id), (t.V.Penalty, t.V.TurnUser!.Value));
        Assert.Null(await t.Draw(t.Host));
        Assert.Equal((9, 0, t[1].Id), (t.Count(t.Host), t.V.Penalty, t.V.TurnUser!.Value));
    }

    // ---------- playing ----------

    [Fact]
    public async Task Play_MatchingCard_MovesTurn()
    {
        var t = new SonKartTable();
        t.Deal("c5", H(["c7"], []));
        Assert.Null(await t.Begin());
        var turn = t.V.Turn;
        Assert.Null(await t.Play(t.Host, "c7"));
        Assert.Equal(6, t.Count(t.Host));
        Assert.True(SonKartTable.Matches(t.V.Top!, "c7"));
        Assert.True(SonKartTable.Matches(Assert.Single(t.V.Under), "c5"));
        Assert.Equal(turn + 1, t.V.Turn);
        Assert.Equal(t[1].Id, t.V.TurnUser);
        Assert.Equal(t.Host.Id, t.V.LastMove!.User);
        Assert.Equal("play", t.V.LastMove.Kind);
    }

    [Fact]
    public async Task Play_Refusals()
    {
        var t = new SonKartTable();
        t.Deal("c5", H(["c7", "h3", "renk"], ["c8"]));
        Assert.Null(await t.Begin());
        Assert.Equal("Sıra sende değil.", await t.Play(t[1], "c8"));
        Assert.Equal("Bu kart elinde yok.", await t.Act(t.Host, "play", new { hand = 1, turn = t.V.Turn, card = t.Card(t[1], "c8").Id }));
        Assert.Equal("Bu kart oynanamaz.", await t.Play(t.Host, "h3"));
        Assert.Equal("Renk seç.", await t.Play(t.Host, "renk"));
        Assert.Equal("Renk seç.", await t.Play(t.Host, "renk", "mavi"));
        Assert.Equal(7, t.Count(t.Host));
    }

    [Fact]
    public async Task StaleTurnAction_IsRefused()
    {
        var t = new SonKartTable();
        t.Deal("c5", H(["c7"], ["c9"]));
        Assert.Null(await t.Begin());
        var stale = t.V.Turn;
        Assert.Null(await t.Play(t.Host, "c7"));
        Assert.Equal("Sıra geçti.", await t.Act(t[1], "play", new { hand = 1, turn = stale, card = t.Card(t[1], "c9").Id }));
        Assert.Equal("Sıra geçti.", await t.Act(t.Host, "draw", new { hand = 1, turn = stale }));
        Assert.False(t.Session.Tick());
    }

    [Fact]
    public async Task Wild_SetsChosenColor()
    {
        var t = new SonKartTable();
        t.Deal("c5", H(["renk"], []));
        Assert.Null(await t.Begin());
        Assert.Null(await t.Play(t.Host, "renk", "murdum"));
        Assert.Equal("murdum", t.V.Color);
    }

    // ---------- special cards ----------

    [Fact]
    public async Task Atla_SkipsNext()
    {
        var t = new SonKartTable(others: 2);
        t.Deal("c5", H(["c-atla"], [], []));
        Assert.Null(await t.Begin());
        Assert.Null(await t.Play(t.Host, "c-atla"));
        Assert.Equal(t[2].Id, t.V.TurnUser);
    }

    [Fact]
    public async Task Don_ReversesDirection()
    {
        var t = new SonKartTable(others: 2);
        t.Deal("c5", H(["c-don"], [], []));
        Assert.Null(await t.Begin());
        Assert.Null(await t.Play(t.Host, "c-don"));
        Assert.Equal((t[2].Id, -1), (t.V.TurnUser!.Value, t.V.Direction));
    }

    [Fact]
    public async Task Don_WithTwo_PlaysAgain()
    {
        var t = new SonKartTable();
        t.Deal("c5", H(["c-don"], []));
        Assert.Null(await t.Begin());
        Assert.Null(await t.Play(t.Host, "c-don"));
        Assert.Equal(t.Host.Id, t.V.TurnUser);
    }

    [Fact]
    public async Task Plus2_NextDrawsTwo_AndLosesTurn()
    {
        var t = new SonKartTable(others: 2);
        t.Deal("c5", H(["c+2"], [], []));
        Assert.Null(await t.Begin());
        Assert.Null(await t.Play(t.Host, "c+2"));
        Assert.Equal((t[1].Id, 2), (t.V.TurnUser!.Value, t.V.Penalty));
        Assert.Null(await t.Draw(t[1]));
        Assert.Equal((9, t[2].Id, 0), (t.Count(t[1]), t.V.TurnUser!.Value, t.V.Penalty));
        Assert.Equal(("penalty", 2), (t.V.LastMove!.Kind, t.V.LastMove.Count));
    }

    [Fact]
    public async Task Stacking_Plus2OnPlus2_PassesSum()
    {
        var t = new SonKartTable(others: 2);
        t.Deal("c5", H(["c+2"], ["h+2"], []));
        Assert.Null(await t.Begin());
        Assert.Null(await t.Play(t.Host, "c+2"));
        Assert.Null(await t.Play(t[1], "h+2"));
        Assert.Equal((t[2].Id, 4), (t.V.TurnUser!.Value, t.V.Penalty));
        Assert.Null(await t.Draw(t[2]));
        Assert.Equal(11, t.Count(t[2]));
        Assert.Equal(t.Host.Id, t.V.TurnUser);
    }

    [Fact]
    public async Task Stacking_Plus4OnlyOnPlus4()
    {
        var t = new SonKartTable();
        t.Deal("c5", H(["+4"], ["h+2", "+4"]));
        Assert.Null(await t.Begin());
        Assert.Null(await t.Play(t.Host, "+4", "cuha"));
        Assert.Equal("Önce cezayı çek ya da aktar.", await t.Play(t[1], "h+2"));
        Assert.Null(await t.Play(t[1], "+4", "hardal"));
        Assert.Equal((8, t.Host.Id, "hardal"), (t.V.Penalty, t.V.TurnUser!.Value, t.V.Color));
        Assert.Null(await t.Draw(t.Host));
        Assert.Equal(14, t.Count(t.Host));
    }

    [Fact]
    public async Task StackingOff_PenaltyIsDrawnAtOnce()
    {
        var t = new SonKartTable();
        t.Deal("c5", H(["c+2"], ["h+2"]));
        Assert.Null(await t.Begin(new SonKartSettings(300, false)));
        Assert.Null(await t.Play(t.Host, "c+2"));
        Assert.Equal(9, t.Count(t[1]));
        Assert.Equal(0, t.V.Penalty);
        Assert.Equal(t.Host.Id, t.V.TurnUser);
    }

    [Fact]
    public async Task StackingOff_OpeningPlusTwo_IsDrawnAtOnce()
    {
        var t = new SonKartTable();
        t.Deal("k+2", H([], []));
        Assert.Null(await t.Begin(new SonKartSettings(300, false)));
        Assert.Equal(9, t.Count(t.Host));
        Assert.Equal(t[1].Id, t.V.TurnUser);
    }

    // ---------- drawing ----------

    [Fact]
    public async Task Draw_Playable_KeepsTurnForThatCardOnly()
    {
        var t = new SonKartTable();
        t.Deal("c5", H(["c7"], []), "c9");
        Assert.Null(await t.Begin());
        Assert.Null(await t.Draw(t.Host));
        Assert.Equal(t.Host.Id, t.V.TurnUser);
        var drawn = t.Card(t.Host, "c9");
        Assert.Equal(drawn.Id, t.V.Drawn);
        Assert.Equal([drawn.Id], t.V.Playable);
        Assert.Equal("Çektiğin kartı oynayabilirsin ya da pas geçebilirsin.", await t.Play(t.Host, "c7"));
        Assert.Null(await t.Pass(t.Host));
        Assert.Equal((t[1].Id, 8), (t.V.TurnUser!.Value, t.Count(t.Host)));
        Assert.Null(t.View(t.Host).Drawn);
    }

    [Fact]
    public async Task Draw_ThenPlayTheDrawnCard()
    {
        var t = new SonKartTable();
        t.Deal("c5", H([], []), "c9");
        Assert.Null(await t.Begin());
        Assert.Null(await t.Draw(t.Host));
        Assert.Null(await t.Play(t.Host, "c9"));
        Assert.Equal((7, t[1].Id), (t.Count(t.Host), t.V.TurnUser!.Value));
    }

    [Fact]
    public async Task Draw_Unplayable_PassesTurn()
    {
        var t = new SonKartTable();
        t.Deal("c5", H([], []), "h3");
        Assert.Null(await t.Begin());
        Assert.Null(await t.Draw(t.Host));
        Assert.Equal((t[1].Id, 8), (t.V.TurnUser!.Value, t.Count(t.Host)));
        Assert.Equal(("draw", 1, null), (t.V.LastMove!.Kind, t.V.LastMove.Count, t.V.LastMove.Card));
    }

    [Fact]
    public async Task Draw_Twice_Refused()
    {
        var t = new SonKartTable();
        t.Deal("c5", H([], []), "c9");
        Assert.Null(await t.Begin());
        Assert.Null(await t.Draw(t.Host));
        Assert.Equal("Zaten kart çektin.", await t.Draw(t.Host));
    }

    [Fact]
    public async Task Pass_BeforeDraw_Refused()
    {
        var t = new SonKartTable();
        t.Deal("c5", H([], []));
        Assert.Null(await t.Begin());
        Assert.Equal("Önce kart çek.", await t.Pass(t.Host));
    }

    static async Task<SonKartTable> EmptyPile()
    {
        var t = new SonKartTable();
        t.Deal("c5", H([], []));
        Assert.Null(await t.Begin());
        while (t.V.DrawPile > 0) Assert.True(t.TimeUp());
        return t;
    }

    static async Task PlayAny(SonKartTable t)
    {
        var who = t.V.TurnUser!.Value;
        var me = t.Players.Single(p => p.User.Id == who).User;
        var v = t.View(me);
        var card = v.Hand.First(c => c.Id == v.Playable[0]);
        Assert.Null(await t.Act(me, "play", new { hand = v.HandNo, turn = v.Turn, card = card.Id, color = "cuha" }));
    }

    [Fact]
    public async Task EmptyDrawPile_ReshufflesDiscards()
    {
        var t = await EmptyPile();
        await PlayAny(t);
        await PlayAny(t);
        var top = t.V.Top;
        var who = t.Players.Single(p => p.User.Id == t.V.TurnUser).User;
        var before = t.Count(who);
        Assert.Null(await t.Draw(who));
        Assert.Equal(before + 1, t.Count(who));
        Assert.Equal(top, t.V.Top);
        Assert.Equal(1, t.V.DrawPile);
    }

    [Fact]
    public async Task NothingToDraw_PassesTurn()
    {
        var t = await EmptyPile();
        var who = t.Players.Single(p => p.User.Id == t.V.TurnUser).User;
        var before = t.Count(who);
        Assert.Null(await t.Draw(who));
        Assert.Equal(before, t.Count(who));
        Assert.NotEqual(who.Id, t.V.TurnUser);
    }

    // ---------- "Son kart!" ----------

    [Fact]
    public async Task ForgotCall_CanBeCaught_PenaltyTwo()
    {
        var t = await HostDownToTwo();
        Assert.Null(await t.Play(t.Host, "c7"));
        Assert.Equal(t.Host.Id, t.V.Catchable);
        Assert.True(t.V.Seats[0].LastCard);
        Assert.Null(await t.Catch(t[1], t.Host));
        Assert.Equal(3, t.Count(t.Host));
        Assert.Null(t.V.Catchable);
        Assert.Equal(("catch", t.Host.Id, 2), (t.V.LastMove!.Kind, t.V.LastMove.User, t.V.LastMove.Count));
    }

    [Fact]
    public async Task CallWithPlay_NotCatchable()
    {
        var t = await HostDownToTwo();
        Assert.Null(await t.Play(t.Host, "c7", call: true));
        Assert.Null(t.V.Catchable);
        Assert.Equal("Yakalanacak kimse yok.", await t.Catch(t[1], t.Host));
    }

    [Fact]
    public async Task CallBeforePlay_NotCatchable()
    {
        var t = await HostDownToTwo();
        Assert.Null(await t.Call(t.Host));
        Assert.Equal("call", t.V.LastMove!.Kind);
        Assert.Null(await t.Play(t.Host, "c7"));
        Assert.Null(t.V.Catchable);
    }

    [Fact]
    public async Task Call_OnlyWithTwoCardsOnYourTurn()
    {
        var t = new SonKartTable();
        t.Deal("c5", H([], []));
        Assert.Null(await t.Begin());
        Assert.Equal("Son kart demek için iki kartın kalmalı.", await t.Call(t.Host));
    }

    [Fact]
    public async Task Call_RefusedWhenNoCardCanBePlayed()
    {
        var t = new SonKartTable();
        t.Deal("c5", H(["c1", "c2", "c3", "c4", "c6", "h7", "h8"], ["c1", "c2", "c3", "c4", "k6"]));
        Assert.Null(await t.Begin());
        foreach (var (mine, theirs) in new[] { ("c1", "c1"), ("c2", "c2"), ("c3", "c3"), ("c4", "c4"), ("c6", "k6") })
        {
            Assert.Null(await t.Play(t.Host, mine));
            Assert.Null(await t.Play(t[1], theirs));
        }
        Assert.Equal(2, t.Count(t.Host)); // h7 h8 on a kiremit 6: nothing to play
        Assert.Equal("Son kart demek için oynayabileceğin bir kartın olmalı.", await t.Call(t.Host));
        Assert.NotEqual("call", t.V.LastMove?.Kind);
    }

    [Fact]
    public async Task DoubleCatch_PenaltyOnce()
    {
        var t = await HostDownToTwo();
        Assert.Null(await t.Play(t.Host, "c7"));
        Assert.Null(await t.Catch(t[1], t.Host));
        Assert.Equal("Yakalanacak kimse yok.", await t.Catch(t[1], t.Host));
        Assert.Equal(3, t.Count(t.Host));
    }

    [Fact]
    public async Task TimeoutDraw_ClosesCatchWindow()
    {
        var t = await HostDownToTwo();
        Assert.Null(await t.Play(t.Host, "c7"));
        Assert.Equal(t.Host.Id, t.V.Catchable);
        Assert.True(t.TimeUp());
        Assert.Null(t.V.Catchable);
        Assert.Equal("Yakalanacak kimse yok.", await t.Catch(t[1], t.Host));
    }

    [Fact]
    public async Task CannotCatchYourself()
    {
        var t = await HostDownToTwo();
        Assert.Null(await t.Play(t.Host, "c7"));
        Assert.Equal("Yakalanacak kimse yok.", await t.Catch(t.Host, t.Host));
    }

    [Fact]
    public async Task CatchWindow_ClosesOnNextMove()
    {
        var t = await HostDownToTwo("h5");
        Assert.Null(await t.Play(t.Host, "c7"));
        Assert.Null(await t.Draw(t[1]));
        Assert.Null(t.V.Catchable);
        Assert.Equal("Yakalanacak kimse yok.", await t.Catch(t[1], t.Host));
    }

    [Fact]
    public async Task LateCall_ClosesWindow()
    {
        var t = await HostDownToTwo();
        Assert.Null(await t.Play(t.Host, "c7"));
        Assert.Null(await t.Call(t.Host));
        Assert.Null(t.V.Catchable);
        Assert.Equal("Yakalanacak kimse yok.", await t.Catch(t[1], t.Host));
    }

    [Fact]
    public async Task ForgetAgain_CaughtAgain()
    {
        var t = await HostDownToTwo("c9", "c9", "h5", "h6");
        Assert.Null(await t.Play(t.Host, "c7"));
        Assert.Null(await t.Catch(t[1], t.Host)); // host: c8 c9 c9
        Assert.Null(await t.Draw(t[1]));
        Assert.Null(await t.Play(t.Host, "c8"));
        Assert.Null(await t.Draw(t[1]));
        Assert.Null(await t.Play(t.Host, "c9"));
        Assert.Equal(t.Host.Id, t.V.Catchable);
        Assert.Null(await t.Catch(t[1], t.Host));
        Assert.Equal(3, t.Count(t.Host));
    }

    // ---------- time ----------

    [Fact]
    public async Task Tick_FalseBeforeTime()
    {
        var t = new SonKartTable();
        t.Deal("c5", H([], []));
        Assert.Null(await t.Begin());
        t.Time.Advance(TimeSpan.FromSeconds(44));
        Assert.False(t.Session.Tick());
        Assert.Equal(1000, t.V.RemainingMs);
    }

    [Fact]
    public async Task Timeout_DrawsOne_AndPasses()
    {
        var t = new SonKartTable();
        t.Deal("c5", H([], []));
        Assert.Null(await t.Begin());
        Assert.True(t.TimeUp());
        Assert.Equal((8, t[1].Id), (t.Count(t.Host), t.V.TurnUser!.Value));
        Assert.Equal(45_000, t.V.RemainingMs);
    }

    [Fact]
    public async Task Timeout_AfterDraw_JustPasses()
    {
        var t = new SonKartTable();
        t.Deal("c5", H([], []), "c9");
        Assert.Null(await t.Begin());
        Assert.Null(await t.Draw(t.Host));
        Assert.True(t.TimeUp());
        Assert.Equal((8, t[1].Id), (t.Count(t.Host), t.V.TurnUser!.Value));
    }

    [Fact]
    public async Task Draw_DoesNotRestartTheClock()
    {
        var t = new SonKartTable();
        t.Deal("c5", H([], []), "c9");
        Assert.Null(await t.Begin());
        t.Time.Advance(TimeSpan.FromSeconds(30));
        Assert.Null(await t.Draw(t.Host));
        Assert.Equal(15_000, t.V.RemainingMs);
    }

    [Fact]
    public async Task Timeout_WithPendingStack_DrawsTheTotal()
    {
        var t = new SonKartTable(others: 2);
        t.Deal("c5", H(["c+2"], ["h+2"], []));
        Assert.Null(await t.Begin());
        Assert.Null(await t.Play(t.Host, "c+2"));
        Assert.Null(await t.Play(t[1], "h+2"));
        Assert.True(t.TimeUp());
        Assert.Equal((11, t.Host.Id, 0), (t.Count(t[2]), t.V.TurnUser!.Value, t.V.Penalty));
    }

    [Fact]
    public async Task ActionAfterTimeUp_IsLate_AndTheNextTickBroadcasts()
    {
        var t = new SonKartTable();
        t.Deal("c5", H(["c7"], []));
        Assert.Null(await t.Begin());
        var turn = t.V.Turn;
        t.Time.Advance(TimeSpan.FromSeconds(46));
        Assert.Equal("Sıra geçti.", await t.Act(t.Host, "play", new { hand = 1, turn, card = t.Card(t.Host, "c7").Id }));
        Assert.Equal(t[1].Id, t.V.TurnUser);
        Assert.True(t.Session.Tick());
        Assert.False(t.Session.Tick());
    }

    // ---------- the end of a hand and of the game ----------

    [Fact]
    public async Task LastCard_EndsHand_ScoresOthers()
    {
        var t = new SonKartTable();
        t.Deal("c5", H(HostRun, Loser), Nines);
        Assert.Null(await t.Begin());
        await Empty(t, t.Host, t[1], HostRun);
        var v = t.V;
        Assert.Equal("handOver", v.Stage);
        Assert.Equal(new HandResult(t.Host.Id, 102, v.Result!.Hands), v.Result);
        Assert.Equal(102, t.Total(t.Host));
        var loser = v.Result.Hands.Single(h => h.User == t[1].Id);
        Assert.Equal((13, 102), (loser.Cards.Count, loser.Points));
        Assert.Empty(v.Result.Hands.Single(h => h.User == t.Host.Id).Cards);
        Assert.Equal(0, v.RemainingMs);
        Assert.Equal("El bitti.", await t.Draw(t[1]));
    }

    [Fact]
    public async Task LastCardPlus2_NextDrawsFirst_ThenScores()
    {
        string[] run = ["c1", "c2", "c3", "c4", "c6", "c7", "c+2"];
        var t = new SonKartTable();
        t.Deal("c5", H(run, Loser), [.. Nines, "k5", "k5"]);
        Assert.Null(await t.Begin());
        await Empty(t, t.Host, t[1], run);
        Assert.Equal(112, t.V.Result!.Points);
        Assert.Equal(15, t.V.Result.Hands.Single(h => h.User == t[1].Id).Cards.Count);
    }

    [Fact]
    public async Task SingleHand_Finishes()
    {
        var t = new SonKartTable();
        t.Deal("c5", H(HostRun, Loser), Nines);
        Assert.Null(await t.Begin(new SonKartSettings(0, true)));
        await Empty(t, t.Host, t[1], HostRun);
        Assert.Equal("finished", t.V.Stage);
        Assert.True(t.Session.IsFinished);
        Assert.Equal([t.Host.Id], t.V.Winners);
        Assert.NotNull(t.V.Result);
    }

    [Fact]
    public async Task NextHand_HostOnly_RotatesStarter()
    {
        var t = new SonKartTable();
        t.Deal("c5", H(HostRun, Loser), Nines);
        Assert.Null(await t.Begin());
        await Empty(t, t.Host, t[1], HostRun);
        Assert.Equal("Bunu yalnızca oda sahibi yapabilir.", await t.Act(t[1], "next", new { hand = 1 }));
        Assert.Equal("Şu an sonraki el yok.", await t.Act(t.Host, "next", new { hand = 0 }));
        Assert.Null(await t.Next());
        var v = t.V;
        Assert.Equal(("playing", 2, t[1].Id), (v.Stage, v.HandNo, v.TurnUser!.Value));
        Assert.Equal((7, 7), (t.Count(t.Host), t.Count(t[1])));
        Assert.Null(v.Result);
        Assert.Equal(102, t.Total(t.Host));
    }

    [Fact]
    public async Task TargetReached_Finishes_ElseHandOver()
    {
        var t = new SonKartTable();
        t.Deal("c5", H(HostRun, Loser), Nines);
        Assert.Null(await t.Begin(new SonKartSettings(200, true)));
        await Empty(t, t.Host, t[1], HostRun);
        Assert.Equal("handOver", t.V.Stage);

        // Hand 2: p1 starts and only draws; the host empties again.
        t.Deal("c5", H(HostRun, Loser), Nines.Append("h8").ToArray());
        Assert.Null(await t.Next());
        await Empty(t, t.Host, t[1], HostRun, otherFirst: true);
        Assert.Equal("finished", t.V.Stage);
        Assert.Equal([t.Host.Id], t.V.Winners);
        Assert.True(t.Total(t.Host) >= 200);
    }

    // ---------- leaving and connection ----------

    [Fact]
    public async Task LeaverOnTurn_PassesTurn_CardsToBottom()
    {
        var t = new SonKartTable(others: 2);
        t.Deal("c5", H([], [], []), "h3");
        Assert.Null(await t.Begin());
        Assert.Null(await t.Draw(t.Host));
        Assert.Equal(t[1].Id, t.V.TurnUser);
        var leaver = t[1];
        t.Remove(leaver);
        Assert.True(t.Session.Tick());
        Assert.Equal(t[1].Id, t.V.TurnUser); // the old p2, now second
        Assert.Equal(2, t.V.Seats.Count);
        Assert.Equal(104 - 21 - 1 - 1 + 7, t.V.DrawPile);
    }

    [Fact]
    public async Task HostLeavingOnTurn_PassesToNext()
    {
        var t = new SonKartTable(others: 2);
        t.Deal("c5", H([], [], []), "h3");
        Assert.Null(await t.Begin());
        var p2 = t[2];
        t.Remove(t.Host);
        Assert.True(t.Session.Tick());
        Assert.Equal(t[0].Id, t.V.TurnUser); // host left on its turn → p1
        Assert.Equal("Sıra sende değil.", await t.Draw(p2));
    }

    [Fact]
    public async Task LeaverOnTurn_AgainstTheClock_PassesTheOtherWay()
    {
        var t = new SonKartTable(others: 2);
        t.Deal("c5", H(["c-don"], [], []));
        Assert.Null(await t.Begin());
        var p1 = t[1];
        Assert.Null(await t.Play(t.Host, "c-don"));
        Assert.Equal(t[2].Id, t.V.TurnUser);
        t.Remove(t[2]);
        Assert.True(t.Session.Tick());
        Assert.Equal(p1.Id, t.V.TurnUser);
    }

    [Fact]
    public async Task StarterLeaving_TheirNeighbourStartsNext()
    {
        var t = new SonKartTable(others: 2);
        t.Deal("c5", H([], HostRun, Loser), Nines);
        Assert.Null(await t.Begin());
        Assert.Equal(t.Host.Id, t.V.TurnUser);
        t.Remove(t.Host);
        t.Host = t[0];
        Assert.True(t.Session.Tick());
        await Empty(t, t[0], t[1], HostRun);
        Assert.Equal("handOver", t.V.Stage);
        Assert.Null(await t.Next());
        Assert.Equal(t[0].Id, t.V.TurnUser);
    }

    [Fact]
    public async Task LastTwoBecomeOne_Finishes()
    {
        var t = new SonKartTable();
        t.Deal("c5", H([], []));
        Assert.Null(await t.Begin());
        var host = t.Host;
        t.Remove(t[1]);
        Assert.True(t.Session.Tick());
        Assert.Equal("finished", t.V.Stage);
        Assert.Equal([host.Id], t.V.Winners);
    }

    [Fact]
    public async Task LeaverEndsGame_ActionBroadcastsTheEnd()
    {
        var t = new SonKartTable();
        t.Deal("c5", H([], []));
        Assert.Null(await t.Begin());
        t.Remove(t[1]);
        Assert.Null(await t.Draw(t.Host));
        Assert.Equal("finished", t.V.Stage);
        Assert.Equal("Oyun bitti.", await t.Draw(t.Host));
    }

    [Fact]
    public async Task Disconnected_StillSeated_TimerRuns()
    {
        var t = new SonKartTable();
        t.Deal("c5", H(["c7"], []));
        Assert.Null(await t.Begin());
        t.SetConnected(t[1], false);
        Assert.Null(await t.Play(t.Host, "c7"));
        Assert.True(t.TimeUp());
        Assert.Equal((8, t.Host.Id), (t.Count(t[1]), t.V.TurnUser!.Value));
        Assert.False(t.V.Seats[1].Connected);
    }

    // ---------- views ----------

    [Fact]
    public async Task View_HidesOthersHands_SpectatorSeesNoHand()
    {
        var t = new SonKartTable();
        t.Deal("c5", H([], []));
        Assert.Null(await t.Begin());
        var late = t.Add("late");
        Assert.Equal(7, t.Hand(t.Host).Count);
        Assert.Equal(7, t.Hand(t[1]).Count);
        Assert.Empty(t.Hand(t.Host).Select(c => c.Id).Intersect(t.Hand(t[1]).Select(c => c.Id)));
        var spectator = t.View(late);
        Assert.False(spectator.IsPlayer);
        Assert.Empty(spectator.Hand);
        Assert.Empty(spectator.Playable);
        Assert.Equal("Bu oyunda oynamıyorsun.", await t.Draw(late));
    }

    [Fact]
    public async Task View_PlayableListsMyPlayableCards()
    {
        var t = new SonKartTable();
        t.Deal("c5", H(["c7", "h5", "renk", "h3"], []));
        Assert.Null(await t.Begin());
        var mine = t.Hand(t.Host);
        var expected = mine.Where(c => new[] { "c7", "h5", "renk" }.Any(s => SonKartTable.Matches(c, s))).Select(c => c.Id).Order();
        Assert.Equal(expected, t.V.Playable.Order());
        Assert.Empty(t.View(t[1]).Playable);
        Assert.Equal(SonKartCards.Sorted(mine).Select(c => c.Id), mine.Select(c => c.Id));
    }
}
