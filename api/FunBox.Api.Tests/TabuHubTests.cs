using System.Net.Http.Json;
using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Data;
using FunBox.Api.Games.Tabu;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FunBox.Api.Tests;

[Collection("api")]
public class TabuHubTests(ApiFactory api)
{
    private record CodeBody(string Code);

    private Task<AuthResponse> NewUser() => api.RegisterAsync("b" + Guid.NewGuid().ToString("N")[..10]);

    private static TabuView? Tv(RoomView? r) => r?.Game is JsonElement g ? g.Deserialize<TabuView>(JsonSerializerOptions.Web) : null;

    /// <summary>Every text value in the game part of a message, exactly as it went over the wire.</summary>
    private static HashSet<string> Texts(RoomView r)
    {
        var found = new HashSet<string>();
        void Walk(JsonElement e)
        {
            switch (e.ValueKind)
            {
                case JsonValueKind.String: found.Add(e.GetString()!); break;
                case JsonValueKind.Object: foreach (var p in e.EnumerateObject()) Walk(p.Value); break;
                case JsonValueKind.Array: foreach (var x in e.EnumerateArray()) Walk(x); break;
            }
        }
        if (r.Game is JsonElement g) Walk(g);
        return found;
    }

    private static async Task<string> Act(HubClient c, string action, object? payload = null) =>
        await c.Invoke<string>("GameAction", action, JsonSerializer.SerializeToElement(payload ?? new { }));

    private sealed record Table(string Code, HubClient H, HubClient A, HubClient B, HubClient C) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            foreach (var c in new[] { H, A, B, C }) await c.DisposeAsync();
        }
    }

    /// <summary>Host + three players, Tabu begun: host, A | B, C. The host narrates first.</summary>
    private async Task<Table> Begun()
    {
        var users = new[] { await NewUser(), await NewUser(), await NewUser(), await NewUser() };
        var res = await api.CreateAuthedClient(users[0].Token).PostAsync("/api/rooms", null);
        var code = (await res.Content.ReadFromJsonAsync<CodeBody>())!.Code;
        var c = new HubClient[4];
        for (var i = 0; i < 4; i++)
        {
            c[i] = await HubClient.ConnectAsync(api, users[i].Token);
            Assert.Equal("ok", await c[i].Invoke<string>("JoinRoom", code));
        }
        Assert.True(await c[0].Invoke<bool>("SelectGame", "tabu"));
        Assert.Equal("ok", await c[0].Invoke<string>("StartGame"));
        for (var i = 0; i < 4; i++) Assert.Equal("ok", await Act(c[i], "joinTeam", new { team = i / 2 }));
        Assert.Equal("ok", await Act(c[0], "begin"));
        await HubClient.WaitFor(() => Tv(c[3].LastRoom) is { Stage: "ready" } v ? v : null);
        return new Table(code, c[0], c[1], c[2], c[3]);
    }

    private static Task<TabuView> TurnAt(HubClient c, int seq) =>
        HubClient.WaitFor(() => Tv(c.LastRoom) is { Turn.Seq: var s } v && s == seq ? v : null);

    /// <summary>The narrator says ready and gets <paramref name="correct"/> cards right; returns every word and forbidden word shown.</summary>
    private async Task<List<string>> NarrateAsync(Table t, int correct)
    {
        var shown = new List<string>();
        Assert.Equal("ok", await Act(t.H, "ready"));
        for (var seq = 1; seq <= correct + 1; seq++)
        {
            var card = (await TurnAt(t.H, seq)).Turn!.Card!;
            shown.Add(card.Word);
            shown.AddRange(card.Forbidden);
            if (seq <= correct)
            {
                api.Time.Advance(TabuSession.MinCardTime);
                Assert.Equal("ok", await Act(t.H, "correct", new { seq }));
            }
        }
        return shown;
    }

    [Fact]
    public async Task FullTurn_ThroughHub()
    {
        await using var t = await Begun();
        Assert.Equal("ok", await Act(t.H, "ready"));
        var first = (await TurnAt(t.B, 1)).Turn!.Card!.Word;
        api.Time.Advance(TabuSession.MinCardTime);
        Assert.Equal("ok", await Act(t.H, "correct", new { seq = 1 }));
        var second = (await TurnAt(t.B, 2)).Turn!.Card!.Word;
        api.Time.Advance(TabuSession.MinCardTime);
        Assert.Equal("ok", await Act(t.B, "taboo", new { seq = 2 }));
        await TurnAt(t.B, 3);

        api.Time.Advance(TimeSpan.FromSeconds(60)); // no action: the game clock ends the turn and broadcasts it
        var ready = await HubClient.WaitFor(() => Tv(t.B.LastRoom) is { Stage: "ready" } v ? v : null, 10_000);

        Assert.Equal([first], ready.Ready!.Last!.Correct);
        Assert.Equal([second], ready.Ready.Last.Taboo);
        Assert.NotNull(ready.Ready.Last.TimedOut);
        Assert.True(ready.Ready.IsMe);
        Assert.Equal([0, 0], ready.Teams.Select(x => x.Score));
    }

    [Fact]
    public async Task Teammate_NeverReceivesTheWord_OverTheWire()
    {
        await using var t = await Begun();
        var shown = await NarrateAsync(t, correct: 3);
        await TurnAt(t.A, 4);

        var duringTurn = t.A.Rooms.Where(r => Tv(r) is { Stage: "turn" }).ToList();
        Assert.NotEmpty(duringTurn);
        foreach (var message in duringTurn) Assert.Empty(Texts(message).Intersect(shown));
    }

    [Fact]
    public async Task LateJoiner_SeesNoCard_AndIsNotRecordedAsSeen()
    {
        await using var t = await Begun();
        var late = await NewUser();
        await using var e = await HubClient.ConnectAsync(api, late.Token);
        Assert.Equal("ok", await e.Invoke<string>("JoinRoom", t.Code));

        var shown = await NarrateAsync(t, correct: 2);
        await TurnAt(e, 3);
        api.Time.Advance(TimeSpan.FromSeconds(60));
        var ready = await HubClient.WaitFor(() => Tv(e.LastRoom) is { Stage: "ready" } v ? v : null, 10_000);

        Assert.Null(ready.Ready!.Last);
        Assert.Equal("spectator", e.Rooms.Select(Tv).First(v => v?.Turn is not null)!.Turn!.Role);
        foreach (var message in e.Rooms) Assert.Empty(Texts(message).Intersect(shown));
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(0, await db.SeenCards.CountAsync(s => s.UserId == late.User.Id));
    }

    [Fact]
    public async Task TeamsSurviveReturnToLobby()
    {
        await using var t = await Begun();
        var before = Tv(t.H.LastRoom)!.Teams.Select(x => x.Players.Select(p => p.Id).ToList()).ToList();

        Assert.Equal("ok", await t.H.Invoke<string>("EndGame"));
        await HubClient.WaitFor(() => t.H.LastRoom is { Phase: "lobby" } r ? r : null);
        Assert.Equal("ok", await t.H.Invoke<string>("StartGame"));
        var setup = await HubClient.WaitFor(() => Tv(t.H.LastRoom) is { Stage: "setup" } v ? v : null);

        Assert.Equal(before, setup.Teams.Select(x => x.Players.Select(p => p.Id).ToList()));
        Assert.Empty(setup.Unassigned);
    }
}
