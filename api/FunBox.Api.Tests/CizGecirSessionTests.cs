using FunBox.Api.Common;
using FunBox.Api.Games.CizGecir;

namespace FunBox.Api.Tests;

public class CizGecirSessionTests
{
    // ---------- setup ----------

    [Fact]
    public async Task Settings_HostOnly_Remembered()
    {
        var t = new CizGecirTable();
        Assert.Equal("Geçersiz ayar.", await t.Act(t.Host, "settings", new { pace = "cokhizli", length = "tam" }));
        Assert.Equal("Geçersiz ayar.", await t.Act(t.Host, "settings", new { pace = "normal", length = "uzun" }));
        Assert.Equal("Bunu yalnızca oda sahibi yapabilir.", await t.Act(t[1], "settings", new { pace = "yavas", length = "kisa" }));
        Assert.Null(await t.Begin(new CizSettings("yavas", "kisa")));
        Assert.Equal(new CizSettings("yavas", "kisa"), t.Remembered);
        Assert.Equal(new CizSettings("yavas", "kisa"), t.V.Settings);
        Assert.Equal("Oyun başladı.", await t.Act(t.Host, "settings", new { pace = "normal", length = "tam" }));
    }

    [Fact]
    public async Task Begin_NeedsThree()
    {
        var t = new CizGecirTable(others: 2);
        t.SetConnected(t[2], false);
        Assert.Equal("En az 3 kişi gerekli.", await t.Begin());
        Assert.Equal("Bunu yalnızca oda sahibi yapabilir.", await t.Act(t[1], "begin"));
        t.SetConnected(t[2], true);
        Assert.Equal(3, t.V.Candidates.Count);
        Assert.Null(await t.Begin());
        Assert.Equal("playing", t.V.Stage);
    }

    [Fact]
    public async Task Begin_FixesPlayers_LateJoinerSpectates()
    {
        var t = new CizGecirTable();
        await t.Begin();
        var late = t.Add("late");
        var v = t.View(late);
        Assert.False(v.IsPlayer);
        Assert.Null(v.Task);
        Assert.Equal(3, v.Players.Count);
        Assert.Equal("Bu oyunda oynamıyorsun.", await t.Write(late, "merhaba"));
        Assert.True(t.View(t[1]).IsPlayer);
        Assert.Equal(8, t.V.GameId.Length);
    }

    [Theory]
    [InlineData(3, "kisa", 3)]
    [InlineData(7, "kisa", 4)]
    [InlineData(7, "tam", 7)]
    [InlineData(4, "kisa", 3)]
    public async Task Steps_FullAndShort(int players, string length, int steps)
    {
        var t = new CizGecirTable(others: players - 1);
        await t.Begin(new CizSettings("normal", length));
        Assert.Equal(steps, t.V.Steps);
    }

    // ---------- the chain ----------

    [Fact]
    public async Task Kinds_WriteDrawDescribe()
    {
        var t = new CizGecirTable(others: 3);
        await t.Begin();
        var kinds = new List<string>();
        for (var k = 0; k < 4; k++)
        {
            Assert.Equal(k, t.V.Step);
            kinds.Add(t.V.Kind!);
            await t.AllDo();
        }
        Assert.Equal(["write", "draw", "describe", "draw"], kinds);
        Assert.Equal("album", t.V.Stage);
    }

    [Fact]
    public async Task Chain_RotatesAlbums()
    {
        var t = new CizGecirTable(others: 3);
        await t.Begin();
        var order = t.Order;
        await t.AllDo();
        for (var k = 1; k < 4; k++)
        {
            for (var i = 0; i < 4; i++)
            {
                // Everyone always gets their left neighbour's work.
                var task = t.Task(order[i]);
                Assert.Equal(order[(i + 3) % 4].Id, task.Prompt!.Author);
                if (k == 1) Assert.Equal($"{order[(i + 3) % 4].Username} 0", task.Prompt.Text);
            }
            await t.AllDo();
        }
    }

    [Fact]
    public async Task Prompt_IsPreviousEntry()
    {
        var t = new CizGecirTable();
        await t.Begin();
        await t.AllDo();
        var task = t.Task(t[1]);
        Assert.Equal("draw", task.Kind);
        Assert.Equal("text", task.Prompt!.Kind);
        Assert.Equal("host 0", task.Prompt.Text);
        Assert.False(task.Redo);
        Assert.False(task.PromptSkipped);
        await t.AllDo();
        var describe = t.Task(t[2]);
        Assert.Equal("drawing", describe.Prompt!.Kind);
        Assert.NotNull(describe.Prompt.DrawingId);
        Assert.Equal(t[1].Id, describe.Prompt.Author);
    }

    // ---------- submitting ----------

    [Fact]
    public async Task Submit_Text_CleanedAndLimited()
    {
        var t = new CizGecirTable();
        await t.Begin();
        Assert.Null(await t.Write(t.Host, "  a   b \n c "));
        Assert.Equal("a b c", t.Task(t.Host).Text);
        Assert.True(t.Task(t.Host).Submitted);
        Assert.Equal("En fazla 80 karakter.", await t.Write(t[1], new string('a', 81)));
        Assert.Null(await t.Write(t[1], new string('a', 80)));
        Assert.Equal("Bir şey yaz.", await t.Write(t[2], "   "));
    }

    [Fact]
    public async Task Submit_WrongKind_Refused()
    {
        var t = new CizGecirTable();
        await t.Begin();
        Assert.Equal("Bu adımda yazı yazılır.", await t.Draw(t.Host));
        await t.AllDo();
        Assert.Equal("Bu adımda çizim yapılır.", await t.Write(t.Host, "kedi"));
        Assert.Equal("Çizim okunamadı.", await t.Act(t.Host, "submit", new { step = 1, drawing = new { ops = new[] { new { t = "x" } } } }));
    }

    [Fact]
    public async Task Submit_StaleStep_Refused()
    {
        var t = new CizGecirTable();
        await t.Begin();
        await t.AllDo();
        Assert.Equal("Bu adım bitti.", await t.Act(t.Host, "submit", new { step = 0, text = "geç" }));
    }

    [Fact]
    public async Task Resubmitting_ADrawing_ReplacesIt()
    {
        var t = new CizGecirTable();
        await t.Begin();
        await t.AllDo();
        Assert.Null(await t.Draw(t.Host));
        var first = t.Task(t.Host).DrawingId;
        await t.Edit(t.Host);
        Assert.Null(await t.Draw(t.Host, 2));
        var second = t.Task(t.Host).DrawingId;
        Assert.NotEqual(first, second);
        Assert.Null(t.Session.AssetFor(t.Host.Id, first!));
        Assert.NotNull(t.Session.AssetFor(t.Host.Id, second!));
    }

    [Fact]
    public async Task Edit_ClearsDone_KeepsSubmission()
    {
        var t = new CizGecirTable();
        await t.Begin();
        await t.Write(t.Host, "ilk");
        Assert.Contains(t.Host.Id, t.V.Done);
        Assert.Null(await t.Edit(t.Host));
        Assert.DoesNotContain(t.Host.Id, t.V.Done);
        Assert.False(t.Task(t.Host).Submitted);
        Assert.Equal("ilk", t.Task(t.Host).Text);
        Assert.True(t.TimeUp());
        Assert.Equal(1, t.V.Step);
        Assert.Equal("ilk", t.Task(t[1]).Prompt!.Text);
        Assert.False(t.Task(t[1]).PromptSkipped);
    }

    [Fact]
    public async Task AllDone_EndsEarly()
    {
        var t = new CizGecirTable(others: 3);
        await t.Begin();
        for (var i = 0; i < 3; i++) await t.Write(t[i], "x");
        Assert.Equal(0, t.V.Step);
        Assert.Equal(3, t.V.Done.Count);
        await t.Write(t[3], "x");
        Assert.Equal(1, t.V.Step);
        Assert.Empty(t.V.Done);
    }

    [Fact]
    public async Task Editing_PreventsEarlyEnd()
    {
        var t = new CizGecirTable();
        await t.Begin();
        await t.Write(t.Host, "x");
        await t.Edit(t.Host);
        await t.Write(t[1], "x");
        await t.Write(t[2], "x");
        Assert.Equal(0, t.V.Step);
    }

    // ---------- time ----------

    [Fact]
    public async Task Durations_PerPace()
    {
        var t = new CizGecirTable();
        await t.Begin();
        Assert.Equal(40_000, t.V.RemainingMs);
        await t.AllDo();
        Assert.Equal(90_000, t.V.RemainingMs);

        var f = new CizGecirTable();
        await f.Begin(new CizSettings("hizli", "tam"));
        Assert.Equal(20_000, f.V.RemainingMs);
        var s = new CizGecirTable();
        await s.Begin(new CizSettings("yavas", "tam"));
        await s.AllDo();
        Assert.Equal(180_000, s.V.RemainingMs);
    }

    [Fact]
    public async Task Submit_InGrace_IsKept()
    {
        var t = new CizGecirTable();
        await t.Begin();
        t.Time.Advance(TimeSpan.FromSeconds(42));
        Assert.False(t.Session.Tick());
        Assert.Equal(0, t.V.RemainingMs);
        Assert.Null(await t.Write(t.Host, "son anda"));
        t.Time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(t.Session.Tick());
        Assert.Equal("son anda", t.Task(t[1]).Prompt!.Text);
    }

    [Fact]
    public async Task Submit_AfterGrace_Refused()
    {
        var t = new CizGecirTable();
        await t.Begin();
        t.Time.Advance(TimeSpan.FromSeconds(43));
        Assert.Equal("Bu adım bitti.", await t.Act(t.Host, "submit", new { step = 0, text = "geç" }));
        // The step closed while refusing, so the next tick must broadcast it.
        Assert.True(t.Session.Tick());
        Assert.Equal(1, t.V.Step);
    }

    [Fact]
    public async Task Untimed_NoDeadline_EndStepClosesAfterGrace()
    {
        var t = new CizGecirTable();
        await t.Begin(new CizSettings("suresiz", "tam"));
        Assert.Null(t.V.RemainingMs);
        t.Time.Advance(TimeSpan.FromHours(1));
        Assert.False(t.Session.Tick());
        Assert.Equal("Bunu yalnızca oda sahibi yapabilir.", await t.Act(t[1], "endStep", new { step = 0 }));
        Assert.Null(await t.Act(t.Host, "endStep", new { step = 0 }));
        Assert.Equal(0, t.V.RemainingMs);
        Assert.Null(await t.Write(t[1], "yetişti"));
        t.Time.Advance(TimeSpan.FromSeconds(2));
        Assert.False(t.Session.Tick());
        t.Time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(t.Session.Tick());
        Assert.Equal(1, t.V.Step);
        Assert.Null(t.V.RemainingMs);
        Assert.Equal("yetişti", t.Task(t[2]).Prompt!.Text);
    }

    [Fact]
    public async Task EndStep_Timed_PullsDeadlineIn()
    {
        var t = new CizGecirTable();
        await t.Begin();
        Assert.Null(await t.Act(t.Host, "endStep", new { step = 0 }));
        Assert.Equal(0, t.V.RemainingMs);
        t.Time.Advance(CizGecirSession.Grace);
        Assert.True(t.Session.Tick());
        Assert.Equal(1, t.V.Step);
    }

    // ---------- empty steps ----------

    [Fact]
    public async Task EmptyFirst_GetsSuggestion()
    {
        var t = new CizGecirTable();
        await t.Begin();
        await t.Write(t[1], "kedi");
        await t.Write(t[2], "köpek");
        t.TimeUp();
        var prompt = t.Task(t[1]).Prompt!;
        Assert.True(prompt.Suggested);
        Assert.False(prompt.Empty);
        Assert.Equal(CizGecirIdeas.All[0], prompt.Text);
        Assert.False(t.Task(t[1]).PromptSkipped);
    }

    [Fact]
    public async Task EmptyDraw_DescriberGetsSentence_Redo()
    {
        var t = new CizGecirTable();
        await t.Begin();
        await t.AllDo();
        // p1 draws nothing (a blank drawing counts as nothing); the others draw.
        await t.Draw(t[1], strokes: 0);
        await t.Draw(t.Host);
        await t.Draw(t[2]);
        Assert.Equal(2, t.V.Step);
        var task = t.Task(t[2]);
        Assert.Equal("describe", task.Kind);
        Assert.Equal("text", task.Prompt!.Kind);
        Assert.Equal("host 0", task.Prompt.Text);
        Assert.True(task.Redo);
        Assert.True(task.PromptSkipped);
    }

    [Fact]
    public async Task Idea_OnlyInWriteStep()
    {
        var t = new CizGecirTable();
        await t.Begin();
        Assert.Null(t.Task(t.Host).Idea);
        Assert.Null(await t.Act(t.Host, "idea", new { step = 0 }));
        Assert.Equal(CizGecirIdeas.All[0], t.Task(t.Host).Idea);
        Assert.Null(await t.Act(t.Host, "idea", new { step = 0 }));
        Assert.Equal(CizGecirIdeas.All[1], t.Task(t.Host).Idea);
        Assert.Null(t.Task(t[1]).Idea);
        await t.AllDo();
        Assert.Equal("Bu adımda çizim yapılır.", await t.Act(t.Host, "idea", new { step = 1 }));
    }

    // ---------- leavers ----------

    [Fact]
    public async Task Leaver_NotWaitedFor_StepsEmpty()
    {
        var t = new CizGecirTable(others: 3);
        await t.Begin();
        await t.AllDo();
        var gone = t[3];
        t.Remove(gone);
        foreach (var u in new[] { t.Host, t[1], t[2] }) await t.Draw(u);
        Assert.Equal(2, t.V.Step);
        // p3 drew album 2 in step 1; its describer (host, i=0 … album (0-2) mod 4 = 2) gets the sentence back.
        var task = t.Task(t.Host);
        Assert.True(task.PromptSkipped);
        Assert.Equal("text", task.Prompt!.Kind);
    }

    [Fact]
    public async Task Leaver_WhoWasTheLastToWaitFor_EndsTheStepOnTick()
    {
        var t = new CizGecirTable(others: 3);
        await t.Begin();
        foreach (var u in new[] { t.Host, t[1], t[2] }) await t.Write(u, "x");
        Assert.Equal(0, t.V.Step);
        t.Remove(t[3]);
        Assert.True(t.Session.Tick());
        Assert.Equal(1, t.V.Step);
    }

    [Fact]
    public async Task Rejoiner_ContinuesFromCurrentStep()
    {
        var t = new CizGecirTable(others: 3);
        await t.Begin();
        var p3 = t[3];
        t.Remove(p3);
        await t.AllDo();
        t.Readd(p3);
        Assert.True(t.View(p3).IsPlayer);
        Assert.Equal("draw", t.Task(p3).Kind);
        Assert.Null(await t.Draw(p3));
        Assert.Contains(p3.Id, t.V.Done);
    }

    [Fact]
    public async Task Disconnected_DoesNotBlockEarlyEnd()
    {
        var t = new CizGecirTable(others: 3);
        await t.Begin();
        t.SetConnected(t[3], false);
        foreach (var u in new[] { t.Host, t[1], t[2] }) await t.Write(u, "x");
        Assert.Equal(1, t.V.Step);
        Assert.True(t.Task(t.Host).Prompt!.Suggested);
    }

    [Fact]
    public async Task AllDisconnected_DoesNotCascade()
    {
        var t = new CizGecirTable();
        await t.Begin();
        foreach (var u in new[] { t.Host, t[1], t[2] }) t.SetConnected(u, false);
        for (var i = 0; i < 10; i++)
        {
            t.Time.Advance(TimeSpan.FromSeconds(1));
            t.Session.Tick();
        }
        Assert.Equal(0, t.V.Step);
        Assert.Equal("playing", t.V.Stage);
    }

    [Fact]
    public async Task BelowTwo_JumpsToAlbum()
    {
        var t = new CizGecirTable();
        await t.Begin();
        await t.Write(t.Host, "kalan");
        var (p1, p2) = (t[1], t[2]);
        t.Remove(p1);
        t.Remove(p2);
        Assert.True(t.Session.Tick());
        Assert.Equal("album", t.V.Stage);
        var show = t.V.Show!;
        Assert.Equal(0, show.Album);
        Assert.Equal(3, show.Total);
        Assert.Equal("kalan", show.Entries[0].Text);
    }

    // ---------- the album ----------

    private static async Task<CizGecirTable> Played(int others = 2)
    {
        var t = new CizGecirTable(others);
        await t.Begin();
        while (t.V.Stage == "playing") await t.AllDo();
        return t;
    }

    private static Task<string?> Next(CizGecirTable t, UserDto? who = null) =>
        t.Act(who ?? t.Host, "next", new { album = t.V.Show!.Album, revealed = t.V.Show.Revealed });

    [Fact]
    public async Task Album_RevealOrder_HostOnly()
    {
        var t = await Played();
        var show = t.V.Show!;
        Assert.Equal((0, 3, 1, 3), (show.Album, show.Albums, show.Revealed, show.Total));
        Assert.Equal(t.Order[0].Id, show.Owner);
        Assert.Single(show.Entries);
        Assert.Equal("Bunu yalnızca oda sahibi yapabilir.", await Next(t, t[1]));
        Assert.Equal("Zaten açıldı.", await t.Act(t.Host, "next", new { album = 0, revealed = 2 }));
        var nexts = 0;
        while (t.V.Stage == "album")
        {
            Assert.Null(await Next(t));
            nexts++;
            if (t.V.Show is { } s) Assert.Equal(s.Revealed, s.Entries.Count);
        }
        Assert.Equal(9, nexts);
        Assert.Equal("finished", t.V.Stage);
    }

    [Fact]
    public async Task Next_BeforeAlbum_Refused()
    {
        var t = new CizGecirTable();
        await t.Begin();
        Assert.Equal("Albüm gösterimi başlamadı.", await t.Act(t.Host, "next", new { album = 0, revealed = 1 }));
    }

    [Fact]
    public async Task Finished_ListsAllAlbums()
    {
        var t = await Played(others: 3);
        while (t.V.Stage == "album") await Next(t);
        var albums = t.V.Albums!;
        Assert.Equal(4, albums.Count);
        for (var a = 0; a < 4; a++)
        {
            Assert.Equal(t.Order[a].Id, albums[a].Owner);
            Assert.Equal(["text", "drawing", "text", "drawing"], albums[a].Entries.Select(e => e.Kind));
            for (var k = 0; k < 4; k++) Assert.Equal(t.Order[(a + k) % 4].Id, albums[a].Entries[k].Author);
            Assert.Equal($"{t.Order[a].Username} 0", albums[a].Entries[0].Text);
        }
        Assert.True(t.Session.IsFinished);
    }

    // ---------- who may see a drawing ----------

    [Fact]
    public async Task Asset_Permissions()
    {
        var t = new CizGecirTable();
        await t.Begin();
        await t.AllDo();
        await t.AllDo();
        // Step 2: p2 describes album 0, drawn by p1; host drew album 2, p1 drew album 0, p2 drew album 1.
        var p1Drawing = t.Task(t[2]).Prompt!.DrawingId!;
        var hostDrawing = t.Task(t[1]).Prompt!.DrawingId!;
        var p2Drawing = t.Task(t.Host).Prompt!.DrawingId!;
        Assert.NotNull(t.Session.AssetFor(t[2].Id, p1Drawing));
        Assert.Null(t.Session.AssetFor(t[2].Id, hostDrawing));
        Assert.NotNull(t.Session.AssetFor(t.Host.Id, hostDrawing));
        Assert.Null(t.Session.AssetFor(t[1].Id, p2Drawing));
        Assert.Null(t.Session.AssetFor(t[1].Id, "nope"));

        await t.AllDo();
        var watcher = t.Add("izleyici");
        Assert.Equal("album", t.V.Stage);
        // Album 0's drawing (step 1, by p1) is not revealed yet.
        Assert.Null(t.Session.AssetFor(watcher.Id, p1Drawing));
        Assert.Null(t.Session.AssetFor(t.Host.Id, p1Drawing));
        await Next(t);
        Assert.NotNull(t.Session.AssetFor(watcher.Id, p1Drawing));
        Assert.Null(t.Session.AssetFor(watcher.Id, hostDrawing));
        while (t.V.Stage == "album") await Next(t);
        Assert.NotNull(t.Session.AssetFor(watcher.Id, hostDrawing));
        Assert.NotNull(t.Session.AssetFor(watcher.Id, p2Drawing));
    }

    [Fact]
    public async Task DrawingIds_UniqueAcrossGames()
    {
        // The web client caches drawings by id for the whole page, across games.
        async Task<string> FirstDrawing()
        {
            var t = new CizGecirTable();
            await t.Begin();
            await t.AllDo();
            await t.Draw(t.Host);
            return t.Task(t.Host).DrawingId!;
        }
        Assert.NotEqual(await FirstDrawing(), await FirstDrawing());
    }
}
