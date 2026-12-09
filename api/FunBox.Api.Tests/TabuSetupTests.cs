using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Games.Tabu;
using Microsoft.Extensions.Time.Testing;

namespace FunBox.Api.Tests;

/// <summary>Builds a Tabu session over an in-memory "room" for direct rule tests.</summary>
public class TabuTable
{
    public List<TabuPlayer> Players { get; } = [];
    public FakeTimeProvider Time { get; } = new(DateTimeOffset.Parse("2026-12-09T20:00:00Z"));
    public FakeTabuCards Cards { get; }
    public UserDto Host { get; set; }
    public TabuMemory? Remembered { get; private set; }
    public TabuSession Session { get; }

    /// <param name="others">Players besides the host, named p1..pN.</param>
    public TabuTable(int others = 3, TabuMemory? remembered = null, Func<TabuTable, TabuMemory>? memory = null, int cards = 100)
    {
        Cards = new FakeTabuCards(cards);
        Host = Add("host");
        for (var i = 1; i <= others; i++) Add($"p{i}");
        Session = new TabuSession(() => Host.Id, () => Players, Cards, Time, memory?.Invoke(this) ?? remembered, m => Remembered = m);
    }

    public UserDto this[int i] => Players[i].User;

    public UserDto Add(string name)
    {
        var u = new UserDto(Guid.NewGuid(), name, 1000 + Players.Count, new AvatarDto("none", null));
        Players.Add(new TabuPlayer(u, true));
        return u;
    }

    public void Leave(UserDto u) => Players.RemoveAll(p => p.User.Id == u.Id);

    public void SetConnected(UserDto u, bool connected)
    {
        var i = Players.FindIndex(p => p.User.Id == u.Id);
        Players[i] = Players[i] with { Connected = connected };
        Session.OnPlayerConnectionChanged(u.Id, connected);
    }

    public Task<string?> Act(UserDto u, string action, object? payload = null) =>
        Session.HandleAsync(u.Id, action, JsonSerializer.SerializeToElement(payload ?? new { }));

    public TabuView View(UserDto u) => (TabuView)Session.ViewFor(u.Id)!;

    /// <summary>Puts players[0..] into teams in the given sizes (by join order) and begins.</summary>
    public async Task Begin(params int[] sizes)
    {
        for (var t = 2; t < sizes.Length; t++) Assert.Null(await Act(Host, "addTeam"));
        var i = 0;
        for (var t = 0; t < sizes.Length; t++)
            for (var k = 0; k < sizes[t]; k++)
                Assert.Null(await Act(this[i++], "joinTeam", new { team = t }));
        Assert.Null(await Act(Host, "begin"));
    }
}

public class TabuSetupTests
{
    private const string HostOnly = "Bunu yalnızca oda sahibi yapabilir.";

    private static List<string> Names(TeamView team) => team.Players.Select(p => p.Username).ToList();

    [Fact]
    public void Start_EveryoneUnassigned_TwoDefaultTeams()
    {
        var t = new TabuTable(3);
        var v = t.View(t.Host);

        Assert.Equal("setup", v.Stage);
        Assert.True(v.IsHost);
        Assert.Equal([("Takım 1", "brick"), ("Takım 2", "felt")], v.Teams.Select(x => (x.Name, x.Color)));
        Assert.All(v.Teams, x => Assert.Empty(x.Players));
        Assert.Equal(4, v.Unassigned.Count);
        Assert.Equal(new TabuSettings(60, 3, "score", 30), v.Settings);
        Assert.False(t.View(t[1]).IsHost);
    }

    [Fact]
    public void Start_RestoresRememberedTeamsAndSettings()
    {
        var gone = Guid.NewGuid();
        var t = new TabuTable(4, memory: t => new TabuMemory(
            [new TabuTeam("Kartallar", "sea", [t[1].Id, t[2].Id, gone]), new TabuTeam("Aslanlar", "plum", [t[3].Id])],
            new TabuSettings(90, 2, "rounds", 4)));
        var v = t.View(t.Host);

        Assert.Equal([("Kartallar", "sea"), ("Aslanlar", "plum")], v.Teams.Select(x => (x.Name, x.Color)));
        Assert.Equal(["p1", "p2"], Names(v.Teams[0]));
        Assert.Equal(["p3"], Names(v.Teams[1]));
        Assert.Equal(["host", "p4"], v.Unassigned.Select(u => u.Username));
        Assert.Equal(new TabuSettings(90, 2, "rounds", 4), v.Settings);
    }

    [Fact]
    public async Task JoinTeam_MovesMe()
    {
        var t = new TabuTable(1);
        Assert.Null(await t.Act(t[1], "joinTeam", new { team = 0 }));
        Assert.Null(await t.Act(t[1], "joinTeam", new { team = 1 }));

        var v = t.View(t[1]);
        Assert.Empty(v.Teams[0].Players);
        Assert.Equal(["p1"], Names(v.Teams[1]));
        Assert.Equal(["host"], v.Unassigned.Select(u => u.Username));
    }

    [Fact]
    public async Task HostOnlyActions_RejectedForOthers()
    {
        var t = new TabuTable(3);
        var p = t[1];
        Assert.Equal(HostOnly, await t.Act(p, "randomize"));
        Assert.Equal(HostOnly, await t.Act(p, "addTeam"));
        Assert.Equal(HostOnly, await t.Act(p, "removeTeam", new { team = 0 }));
        Assert.Equal(HostOnly, await t.Act(p, "renameTeam", new { team = 0, name = "X" }));
        Assert.Equal(HostOnly, await t.Act(p, "colorTeam", new { team = 0, color = "sea" }));
        Assert.Equal(HostOnly, await t.Act(p, "settings", new { turnSeconds = 60, passes = 3, goal = "score", target = 30 }));
        Assert.Equal(HostOnly, await t.Act(p, "moveTeam", new { user = t[2].Id, team = 0 }));
        Assert.Equal(HostOnly, await t.Act(p, "begin"));
    }

    [Fact]
    public async Task HostActions_FollowCurrentHost()
    {
        var t = new TabuTable(3);
        var (oldHost, newHost) = (t.Host, t[1]);
        t.Host = newHost;

        Assert.Equal(HostOnly, await t.Act(oldHost, "randomize"));
        Assert.Null(await t.Act(newHost, "randomize"));
        Assert.True(t.View(newHost).IsHost);
    }

    [Fact]
    public async Task Randomize_BalancesEveryoneAcrossTeams()
    {
        var t = new TabuTable(4);
        Assert.Null(await t.Act(t[1], "joinTeam", new { team = 1 }));

        Assert.Null(await t.Act(t.Host, "randomize"));

        var v = t.View(t.Host);
        Assert.Empty(v.Unassigned);
        Assert.Equal([2, 3], v.Teams.Select(x => x.Players.Count).Order());
        Assert.Equal(5, v.Teams.SelectMany(x => x.Players).Select(u => u.Id).Distinct().Count());
    }

    [Fact]
    public async Task AddTeam_UpToFour_RemoveTeam_DownToTwo()
    {
        var t = new TabuTable(3);
        Assert.Null(await t.Act(t.Host, "addTeam"));
        Assert.Null(await t.Act(t.Host, "addTeam"));
        Assert.Equal("En fazla 4 takım olabilir.", await t.Act(t.Host, "addTeam"));

        var v = t.View(t.Host);
        Assert.Equal(["Takım 1", "Takım 2", "Takım 3", "Takım 4"], v.Teams.Select(x => x.Name));
        Assert.Equal(4, v.Teams.Select(x => x.Color).Distinct().Count());

        Assert.Null(await t.Act(t[1], "joinTeam", new { team = 3 }));
        Assert.Null(await t.Act(t.Host, "removeTeam", new { team = 3 }));
        Assert.Contains(t.View(t.Host).Unassigned, u => u.Id == t[1].Id);
        Assert.Null(await t.Act(t.Host, "removeTeam", new { team = 0 }));
        Assert.Equal("En az 2 takım gerekli.", await t.Act(t.Host, "removeTeam", new { team = 0 }));
    }

    [Fact]
    public async Task Rename_RejectsInvisibleAndStackedCharacters_NormalizesToNfc()
    {
        var t = new TabuTable(3);
        const string Bad = "Takım adında görünmez ya da üst üste binen karakter olamaz.";
        Assert.Equal(Bad, await t.Act(t.Host, "renameTeam", new { team = 0, name = "‮kartal" })); // right-to-left override
        Assert.Equal(Bad, await t.Act(t.Host, "renameTeam", new { team = 0, name = "kar​tal" })); // zero-width space
        Assert.Equal(Bad, await t.Act(t.Host, "renameTeam", new { team = 0, name = "ab" }));
        Assert.Equal(Bad, await t.Act(t.Host, "renameTeam", new { team = 0, name = "z" + new string('́', 6) }));

        Assert.Null(await t.Act(t.Host, "renameTeam", new { team = 0, name = "Güzel ❤️" }));
        Assert.Equal("Güzel ❤️", t.View(t.Host).Teams[0].Name);
    }

    [Fact]
    public async Task RenameAndColor_Validated()
    {
        var t = new TabuTable(3);
        Assert.Null(await t.Act(t.Host, "renameTeam", new { team = 0, name = "  Kartallar " }));
        Assert.Equal("Takım adı 1–16 karakter olmalı.", await t.Act(t.Host, "renameTeam", new { team = 0, name = "   " }));
        Assert.Equal("Takım adı 1–16 karakter olmalı.", await t.Act(t.Host, "renameTeam", new { team = 0, name = new string('a', 17) }));
        Assert.Equal("Bu renk kullanılamaz.", await t.Act(t.Host, "colorTeam", new { team = 0, color = "felt" }));
        Assert.Equal("Bu renk kullanılamaz.", await t.Act(t.Host, "colorTeam", new { team = 0, color = "pink" }));
        Assert.Null(await t.Act(t.Host, "colorTeam", new { team = 0, color = "sea" }));

        Assert.Equal(("Kartallar", "sea"), (t.View(t.Host).Teams[0].Name, t.View(t.Host).Teams[0].Color));
    }

    [Fact]
    public async Task Settings_Validated()
    {
        var t = new TabuTable(3);
        Assert.Null(await t.Act(t.Host, "settings", new { turnSeconds = 90, passes = 0, goal = "rounds", target = 3 }));
        Assert.Equal(new TabuSettings(90, 0, "rounds", 3), t.View(t[1]).Settings);

        object[] bad =
        [
            new { turnSeconds = 50, passes = 3, goal = "score", target = 30 },
            new { turnSeconds = 60, passes = 6, goal = "score", target = 30 },
            new { turnSeconds = 60, passes = 3, goal = "x", target = 30 },
            new { turnSeconds = 60, passes = 3, goal = "score", target = 5 },
            new { turnSeconds = 60, passes = 3, goal = "rounds", target = 21 },
            new { turnSeconds = "60", passes = 3, goal = "score", target = 30 },
        ];
        foreach (var s in bad) Assert.Equal("Geçersiz ayar.", await t.Act(t.Host, "settings", s));
    }

    [Fact]
    public async Task Begin_NeedsFourPlayersAndTwoPerTeam()
    {
        const string need = "En az 4 kişi ve her takımda en az 2 kişi gerekli.";
        var t = new TabuTable(3);
        Assert.Null(await t.Act(t.Host, "joinTeam", new { team = 0 }));
        Assert.Null(await t.Act(t[1], "joinTeam", new { team = 0 }));
        Assert.Null(await t.Act(t[2], "joinTeam", new { team = 1 }));
        Assert.Equal(need, await t.Act(t.Host, "begin"));
        Assert.Null(await t.Act(t[3], "joinTeam", new { team = 0 }));
        Assert.Equal(need, await t.Act(t.Host, "begin")); // 3 + 1
        Assert.Null(await t.Act(t[3], "joinTeam", new { team = 1 }));

        Assert.Null(await t.Act(t.Host, "begin"));
        Assert.Equal("ready", t.View(t.Host).Stage);
    }

    [Fact]
    public async Task Begin_UnassignedPlayersWatch_AndTeamsAreRemembered()
    {
        var t = new TabuTable(5);
        var (leaver, watcher) = (t[4], t[5]);
        foreach (var (p, team) in new[] { (t.Host, 0), (t[1], 0), (leaver, 0), (t[2], 1), (t[3], 1) })
            Assert.Null(await t.Act(p, "joinTeam", new { team }));
        t.Leave(leaver);

        Assert.Null(await t.Act(t.Host, "begin"));

        var memory = t.Remembered!;
        Assert.Equal([t.Host.Id, t[1].Id], memory.Teams[0].Members);
        Assert.Equal([t[2].Id, t[3].Id], memory.Teams[1].Members);
        Assert.Equal(new TabuSettings(60, 3, "score", 30), memory.Settings);
        Assert.DoesNotContain(memory.Teams.SelectMany(x => x.Members), id => id == watcher.Id);
    }

    [Fact]
    public async Task SetupActions_AfterBegin_Rejected()
    {
        var t = new TabuTable(3);
        await t.Begin(2, 2);
        Assert.Equal("Takımlar kilitlendi.", await t.Act(t[1], "joinTeam", new { team = 1 }));
        Assert.Equal("Takımlar kilitlendi.", await t.Act(t.Host, "randomize"));
        Assert.Equal("Takımlar kilitlendi.", await t.Act(t.Host, "settings", new { turnSeconds = 60, passes = 3, goal = "score", target = 30 }));
        Assert.Equal("Takımlar kilitlendi.", await t.Act(t.Host, "begin"));
    }

    [Fact]
    public async Task BadInput_ReturnsMessages()
    {
        var t = new TabuTable(3);
        var stranger = new UserDto(Guid.NewGuid(), "x", 1, new AvatarDto("none", null));
        Assert.Equal("Odada değilsin.", await t.Act(stranger, "joinTeam", new { team = 0 }));
        Assert.Equal("Takım bulunamadı.", await t.Act(t[1], "joinTeam", new { team = 2 }));
        Assert.Equal("Takım bulunamadı.", await t.Act(t[1], "joinTeam", new { team = "0" }));
        Assert.Equal("Oyuncu bulunamadı.", await t.Act(t.Host, "moveTeam", new { user = Guid.NewGuid(), team = 0 }));
        Assert.Null(await t.Act(t.Host, "moveTeam", new { user = t[2].Id, team = 1 }));
        Assert.Equal(["p2"], Names(t.View(t.Host).Teams[1]));
    }
}
