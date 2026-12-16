using FunBox.Api.Games.BenKimim;

namespace FunBox.Api.Tests;

public class BenKimimSessionTests
{
    private const string HostOnly = "Bunu yalnızca oda sahibi yapabilir.";

    // ---------- setup ----------

    [Fact]
    public async Task Settings_HostOnly_Remembered()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Act(t.Host, "settings", new { hands = 9, chat = false }));
        Assert.Equal(new BkSettings(9, false), t.V.Settings);
        Assert.Equal("Geçersiz ayar.", await t.Act(t.Host, "settings", new { hands = 4, chat = true }));
        Assert.Equal(HostOnly, await t.Act(t[1], "settings", new { hands = 3, chat = true }));
        Assert.Null(await t.Begin());
        Assert.Equal(new BkSettings(9, false), t.Remembered);
    }

    [Fact]
    public async Task Begin_NeedsTwo()
    {
        var t = new BenKimimTable(others: 0);
        Assert.Equal("En az 2 kişi gerekli.", await t.Begin());
    }

    [Fact]
    public async Task Seats_AtMostEight()
    {
        var t = new BenKimimTable(others: 9);
        Assert.Equal(8, t.V.Seated.Count);
        Assert.Equal(10, t.V.Candidates.Count);
        Assert.Null(await t.Act(t.Host, "seat", new { user = t[1].Id, seated = false }));
        Assert.Equal(8, t.V.Seated.Count);
        Assert.DoesNotContain(t[1].Id, t.V.Seated);
        Assert.Contains(t[8].Id, t.V.Seated);
        Assert.DoesNotContain(t[9].Id, t.V.Seated);
        Assert.Null(await t.Begin());
        Assert.Equal(8, t.V.Seats.Count);
        Assert.False(t.View(t[1]).IsPlayer);
    }

    [Fact]
    public async Task LateJoiner_Spectates()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        var late = t.Add("late");
        var v = t.View(late);
        Assert.False(v.IsPlayer);
        Assert.All(v.Seats, s => Assert.NotNull(s.Avatar));
        Assert.Empty(v.Down);
    }

    // ---------- the hand ----------

    [Theory]
    [InlineData(2, 24), InlineData(4, 28), InlineData(7, 32)]
    public async Task Board_SizeByPlayers(int others, int size)
    {
        var t = new BenKimimTable(others);
        Assert.Null(await t.Begin());
        Assert.Equal(size, t.V.Board.Count);
        Assert.All(t.Players, p => Assert.Equal(t.V.Board, t.View(p.User).Board));
    }

    [Fact]
    public async Task Heads_Distinct()
    {
        var t = new BenKimimTable(others: 3);
        Assert.Null(await t.Begin());
        var heads = t.Players.Take(4).Select(p => t.HeadOf(p.User)).ToList();
        Assert.Equal(4, heads.Distinct().Count());
        Assert.All(heads, h => Assert.Contains(h, t.V.Board));
    }

    [Fact]
    public async Task Starter_RotatesEachHand()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        Assert.Equal(t.Host.Id, t.V.TurnUser);
        await t.FinishHand();
        Assert.Null(await t.Next());
        Assert.Equal(2, t.V.Hand);
        Assert.Equal(t[1].Id, t.V.TurnUser);
    }

    // ---------- turns ----------

    [Fact]
    public async Task Skip_PassesTurn_CountsQuestion()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        Assert.Equal(1, t.Seat(t.Host).Questions);
        Assert.Equal(0, t.Seat(t[1]).Questions);
        Assert.Null(await t.Skip(t.Host));
        Assert.Equal(t[1].Id, t.V.TurnUser);
        Assert.Equal(1, t.Seat(t[1]).Questions);
        Assert.Null(await t.Skip(t[1]));
        Assert.Null(await t.Skip(t[2]));
        Assert.Equal(2, t.Seat(t.Host).Questions);
    }

    [Fact]
    public async Task Skip_NotYourTurn()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        Assert.Equal("Sıra sende değil.", await t.Skip(t[1]));
    }

    [Fact]
    public async Task StaleTurn_Refused()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        var turn = t.V.Turn;
        Assert.True(t.TimeUp());
        Assert.Equal("Sıra geçti.", await t.Act(t.Host, "skip", new { hand = 1, turn }));
        Assert.Equal("Sıra geçti.", await t.Act(t.Host, "guess", new { hand = 1, turn, avatar = t.HeadOf(t.Host) }));
        Assert.Equal(1, t.Seat(t[1]).Questions);
        Assert.Equal(1, t.Seat(t.Host).Questions);
    }

    [Fact]
    public async Task TimeUp_PassesTurn_CountsQuestion()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        Assert.Equal(150000, t.V.RemainingMs);
        Assert.True(t.TimeUp());
        Assert.Equal(t[1].Id, t.V.TurnUser);
        Assert.Equal(1, t.Seat(t[1]).Questions);
        t.TimeUp();
        t.TimeUp();
        Assert.Equal(t.Host.Id, t.V.TurnUser);
        Assert.Equal(2, t.Seat(t.Host).Questions);
    }

    [Fact]
    public async Task Turns_SkipFinishedPlayers()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        Assert.Null(await t.Guess(t.Host, t.NotHeadOf(t.Host)));
        t.Reveal();
        Assert.Null(await t.Skip(t[1]));
        Assert.Null(await t.Skip(t[2]));
        Assert.Equal(t[1].Id, t.V.TurnUser);
    }

    // ---------- end of a hand, end of the game ----------

    [Fact]
    public async Task HandOver_WhenNobodyPlaying()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        await t.FinishHand();
        Assert.Equal("handOver", t.V.Stage);
        Assert.Null(t.V.TurnUser);
        Assert.All(t.View(t.Host).Seats, s => Assert.NotNull(s.Avatar));
    }

    [Fact]
    public async Task Next_StartsNewHand_NewBoard()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        Assert.Equal("El henüz bitmedi.", await t.Next());
        await t.FinishHand();
        var totals = t.V.Seats.Select(s => s.Total).ToList();
        Assert.Null(await t.Next());
        Assert.Equal("playing", t.V.Stage);
        Assert.Equal(2, t.V.Hand);
        Assert.All(t.V.Seats, s => Assert.Equal("playing", s.Status));
        Assert.Equal(totals, t.V.Seats.Select(s => s.Total).ToList());
        Assert.Equal([0, 1, 0], t.V.Seats.Select(s => s.Questions).ToList());
    }

    [Fact]
    public async Task LastHand_Next_Finishes()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin(new BkSettings(3, true)));
        for (var h = 0; h < 3; h++)
        {
            await t.FinishHand();
            Assert.Null(await t.Next());
        }
        Assert.Equal("finished", t.V.Stage);
        Assert.True(t.Session.IsFinished);
    }

    // ---------- guesses ----------

    [Fact]
    public async Task Guess_Correct_AfterSuspense()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        Assert.Null(await t.Guess(t.Host, t.HeadOf(t.Host)));
        Assert.Equal(t.Host.Id, t.V.Guess!.User);
        Assert.Equal(t.HeadOf(t.Host), t.V.Guess.Avatar);
        Assert.Null(t.V.LastResult);
        Assert.Equal("playing", t.Seat(t.Host).Status);
        Assert.Equal(0, t.Seat(t.Host).HandPoints);
        Assert.True(t.Reveal());
        Assert.Null(t.V.Guess);
        Assert.Equal("found", t.Seat(t.Host).Status);
        Assert.Equal(11, t.Seat(t.Host).HandPoints);
        Assert.Equal(11, t.Seat(t.Host).Total);
        Assert.Equal((t.Host.Id, true, 11), (t.V.LastResult!.User, t.V.LastResult.Correct, t.V.LastResult.Points));
        Assert.Equal(t[1].Id, t.V.TurnUser);
    }

    [Fact]
    public async Task Guess_Wrong_Out_Zero()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        Assert.Null(await t.Guess(t.Host, t.NotHeadOf(t.Host)));
        t.Reveal();
        Assert.Equal("out", t.Seat(t.Host).Status);
        Assert.Equal(0, t.Seat(t.Host).HandPoints);
        Assert.False(t.V.LastResult!.Correct);
    }

    [Fact]
    public async Task Score_FloorsAtFour_FirstBonusOnce()
    {
        var t = new BenKimimTable(others: 1);
        Assert.Null(await t.Begin());
        for (var i = 0; i < 7; i++)
        {
            Assert.Null(await t.Skip(t.Host));
            Assert.Null(await t.Skip(t[1]));
        }
        Assert.Equal(8, t.Seat(t.Host).Questions);
        Assert.Null(await t.Guess(t.Host, t.HeadOf(t.Host)));
        t.Reveal();
        Assert.Equal(6, t.Seat(t.Host).HandPoints);
        Assert.Null(await t.Guess(t[1], t.HeadOf(t[1])));
        t.Reveal();
        Assert.Equal(4, t.Seat(t[1]).HandPoints);
        Assert.Equal("handOver", t.V.Stage);
    }

    [Fact]
    public async Task Guess_OnlyOnTurn_AndOnBoard()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        Assert.Equal("Sıra sende değil.", await t.Guess(t[1], t.HeadOf(t[1])));
        Assert.Equal("Bu kişi tahtada yok.", await t.Guess(t.Host, "zz"));
    }

    [Fact]
    public async Task DuringSuspense_TurnFrozen()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        Assert.Null(await t.Guess(t.Host, t.HeadOf(t.Host)));
        Assert.Null(t.V.RemainingMs);
        t.Time.Advance(TimeSpan.FromSeconds(2));
        Assert.False(t.Session.Tick());
        Assert.Equal(1000, t.V.Guess!.RemainingMs);
        Assert.Equal("Tahmin sürüyor.", await t.Skip(t.Host));
        Assert.Equal("Tahmin sürüyor.", await t.Guess(t.Host, t.HeadOf(t.Host)));
        t.Time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(t.Session.Tick());
        Assert.Equal(t[1].Id, t.V.TurnUser);
        Assert.Equal(150000, t.V.RemainingMs);
    }

    [Fact]
    public async Task GuesserLeavesDuringSuspense_LeftWithZero()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        Assert.Null(await t.Skip(t.Host));
        Assert.Null(await t.Guess(t[1], t.HeadOf(t[1])));
        t.Remove(t[1]);
        t.Session.Tick();
        t.Reveal();
        var p1 = t.V.Seats.Single(s => s.User.Username == "p1");
        Assert.Equal("left", p1.Status);
        Assert.Equal(0, p1.HandPoints);
        Assert.Equal(0, p1.Total);
        Assert.Equal(0, t.V.LastResult!.Points);
        Assert.Equal(t[1].Id, t.V.TurnUser); // p2, now at index 1 after p1 left the room list
    }

    [Fact]
    public async Task OwnAvatar_ShownAfterResult()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        var head = t.HeadOf(t.Host);
        Assert.Null(t.Seat(t.Host).Avatar);
        Assert.Null(await t.Guess(t.Host, t.NotHeadOf(t.Host)));
        Assert.Null(t.Seat(t.Host).Avatar);
        t.Reveal();
        Assert.Equal(head, t.Seat(t.Host).Avatar);
    }

    // ---------- flips ----------

    [Fact]
    public async Task Flip_DownAndUp_Private()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        var (a, b) = (t.V.Board[0], t.V.Board[1]);
        Assert.Null(await t.Flip(t.Host, a, true));
        Assert.Null(await t.Flip(t.Host, b, true));
        Assert.Null(await t.Flip(t.Host, a, false));
        Assert.Equal([b], t.View(t.Host).Down);
        Assert.Empty(t.View(t[1]).Down);
        Assert.Equal("Bu kişi tahtada yok.", await t.Flip(t.Host, "zz", true));
    }

    [Fact]
    public async Task Flip_AnyTime_KeptOnReconnect()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        var a = t.V.Board[2];
        Assert.Null(await t.Flip(t[1], a, true));
        t.SetConnected(t[1], false);
        t.SetConnected(t[1], true);
        Assert.Equal([a], t.View(t[1]).Down);
        await t.FinishHand();
        Assert.Null(await t.Next());
        Assert.Empty(t.View(t[1]).Down);
    }

    // ---------- chat ----------

    [Fact]
    public async Task Chat_LimitsAndRate()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        Assert.Equal("Bir şey yaz.", await t.Chat(t.Host, "   "));
        Assert.Equal("En fazla 120 karakter.", await t.Chat(t.Host, new string('a', 121)));
        Assert.Null(await t.Chat(t.Host, "  selam  "));
        Assert.Equal("selam", t.V.Chat![^1].Text);
        Assert.Equal("Biraz bekle.", await t.Chat(t.Host, "x"));
        t.Time.Advance(TimeSpan.FromSeconds(1));
        Assert.Null(await t.Chat(t.Host, "x"));
        for (var i = 0; i < 49; i++)
        {
            t.Time.Advance(TimeSpan.FromSeconds(1));
            Assert.Null(await t.Chat(t[1], $"m{i}"));
        }
        Assert.Equal(50, t.V.Chat!.Count);
        Assert.Equal("x", t.V.Chat[0].Text);
    }

    [Fact]
    public async Task Chat_Off_HiddenAndRefused()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin(new BkSettings(5, false)));
        Assert.Null(t.V.Chat);
        Assert.Equal("Sohbet kapalı.", await t.Chat(t.Host, "selam"));
    }

    [Fact]
    public async Task Chat_SpectatorCanWrite()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        var late = t.Add("late");
        Assert.Null(await t.Chat(late, "merhaba"));
        Assert.Equal(late.Id, t.V.Chat![^1].User);
    }

    // ---------- people leaving ----------

    [Fact]
    public async Task TurnPlayerLeaves_TurnMovesOn()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        var host = t.Host;
        t.Remove(host);
        Assert.True(t.Session.Tick());
        var v = (BkView)t.Session.ViewFor(t[0].Id)!;
        Assert.Equal(t[0].Id, v.TurnUser);
        Assert.Equal("left", v.Seats.Single(s => s.User.Id == host.Id).Status);
    }

    [Fact]
    public async Task BelowTwo_Finishes()
    {
        var t = new BenKimimTable(others: 1);
        Assert.Null(await t.Begin());
        t.Remove(t[1]);
        Assert.True(t.Session.Tick());
        Assert.Equal("finished", t.V.Stage);
    }

    [Fact]
    public async Task Returner_PlaysNextHand_KeepsTotal()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        var p2 = t[2];
        Assert.Null(await t.Skip(t.Host));
        Assert.Null(await t.Skip(t[1]));
        Assert.Null(await t.Guess(p2, t.HeadOf(p2)));
        t.Reveal();
        var total = t.Seat(p2).Total;
        t.Remove(p2);
        t.Session.Tick();
        await t.FinishHand();
        t.Rejoin(p2);
        Assert.Null(await t.Next());
        Assert.Equal("playing", t.Seat(p2).Status);
        Assert.Equal(total, t.Seat(p2).Total);
    }

    [Fact]
    public async Task Leaver_LeftWithZero_SkippedInTurns()
    {
        var t = new BenKimimTable();
        Assert.Null(await t.Begin());
        var p1 = t[1];
        t.Remove(p1);
        t.Session.Tick();
        Assert.Equal("left", t.Seat(p1).Status);
        Assert.Null(await t.Skip(t.Host));
        Assert.Equal(t[1].Id, t.V.TurnUser); // p2
    }
}
