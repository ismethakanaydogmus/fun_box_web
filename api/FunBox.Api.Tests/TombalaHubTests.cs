using System.Net.Http.Json;
using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Games.Tombala;

namespace FunBox.Api.Tests;

[Collection("api")]
public class TombalaHubTests(ApiFactory api)
{
    private record CodeBody(string Code);
    private static readonly JsonElement Empty = JsonDocument.Parse("{}").RootElement;

    private Task<AuthResponse> NewUser() => api.RegisterAsync("t" + Guid.NewGuid().ToString("N")[..10]);

    private static TombalaView? Tv(RoomView? r) => r?.Game is JsonElement g ? g.Deserialize<TombalaView>(JsonSerializerOptions.Web) : null;

    private static JsonElement P(object o) => JsonSerializer.SerializeToElement(o);

    /// <summary>Host + two players in a room with Tombala started (card selection stage).</summary>
    private async Task<(string code, HubClient h, HubClient a, HubClient b, AuthResponse ua)> Table()
    {
        var (uh, ua, ub) = (await NewUser(), await NewUser(), await NewUser());
        var res = await api.CreateAuthedClient(uh.Token).PostAsync("/api/rooms", null);
        var code = (await res.Content.ReadFromJsonAsync<CodeBody>())!.Code;
        var h = await HubClient.ConnectAsync(api, uh.Token);
        var a = await HubClient.ConnectAsync(api, ua.Token);
        var b = await HubClient.ConnectAsync(api, ub.Token);
        foreach (var c in new[] { h, a, b }) Assert.Equal("ok", await c.Invoke<string>("JoinRoom", code));
        Assert.True(await h.Invoke<bool>("SelectGame", "tombala"));
        Assert.Equal("ok", await h.Invoke<string>("StartGame"));
        await HubClient.WaitFor(() => Tv(b.LastRoom) is { Stage: "setup" } ? b.LastRoom : null);
        return (code, h, a, b, ua);
    }

    private async Task<string> Act(HubClient c, string action, object? payload = null) =>
        await c.Invoke<string>("GameAction", action, payload is null ? Empty : P(payload));

    /// <summary>Draws until <paramref name="done"/> holds for A's latest view, marking A's drawn numbers as they come.</summary>
    private async Task DrawUntil(HubClient h, HubClient a, Func<TombalaDrawState, bool> done)
    {
        for (var i = 0; i < 90; i++)
        {
            api.Time.Advance(TimeSpan.FromSeconds(3));
            var before = Tv(a.LastRoom)!.Drawing!.Drawn.Count;
            Assert.Equal("ok", await Act(h, "draw"));
            var d = (await HubClient.WaitFor(() => Tv(a.LastRoom) is { Drawing: { } s } v && s.Drawn.Count > before ? v : null)).Drawing!;
            var n = d.Drawn[^1];
            for (var card = 0; card < d.MyCards.Count; card++)
                if (d.MyCards[card].Rows.SelectMany(r => r).Contains(n))
                    Assert.Equal("ok", await Act(a, "mark", new { card, number = n }));
            if (done(Tv((await HubClient.WaitFor(() => a.LastRoom))!)!.Drawing!)) return;
        }
        Assert.Fail("never reached");
    }

    [Fact]
    public async Task FullRound_ThroughHub()
    {
        var (_, h, a, b, ua) = await Table();
        await using var _1 = h; await using var _2 = a; await using var _3 = b;
        Assert.Equal("ok", await Act(a, "addCard"));
        Assert.Equal("ok", await Act(b, "addCard"));
        Assert.Equal("ok", await Act(h, "begin"));
        await HubClient.WaitFor(() => Tv(a.LastRoom) is { Stage: "drawing" } ? a.LastRoom : null);

        await DrawUntil(h, a, d => d.Claimable.Count > 0);
        Assert.Equal("ok", await Act(a, "claim"));

        var seenByB = await HubClient.WaitFor(() => Tv(b.LastRoom) is { Drawing.Winners.Count: > 0 } v ? v : null);
        Assert.Equal(ua.User.Id, seenByB.Drawing!.Winners[0].User.Id);
        Assert.Equal(1, seenByB.Drawing.Winners[0].Stage);
    }

    [Fact]
    public async Task Begin_NoCards_ReturnsMessage()
    {
        var (_, h, a, b, _) = await Table();
        await using var _1 = h; await using var _2 = a; await using var _3 = b;
        Assert.Equal("Başlamak için en az iki kişi kart almalı.", await Act(h, "begin"));
    }

    [Fact]
    public async Task OthersCards_NeverInMyView()
    {
        var (_, h, a, b, _) = await Table();
        await using var _1 = h; await using var _2 = a; await using var _3 = b;
        await Act(a, "addCard");
        var aCard = Tv(await HubClient.WaitFor(() => Tv(a.LastRoom) is { MyCards.Count: 1 } ? a.LastRoom : null))!.MyCards[0];
        await HubClient.WaitFor(() => Tv(b.LastRoom) is { Counts.Count: 1 } ? b.LastRoom : null);

        var bJson = ((JsonElement)b.LastRoom!.Game!).GetRawText();

        Assert.DoesNotContain(JsonSerializer.Serialize(aCard.Rows), bJson);
        Assert.Empty(Tv(b.LastRoom)!.MyCards);
    }

    [Fact]
    public async Task JoinDuringSetup_CanTakeCards()
    {
        var (code, h, a, b, _) = await Table();
        await using var _1 = h; await using var _2 = a; await using var _3 = b;
        var late = await NewUser();
        await using var c = await HubClient.ConnectAsync(api, late.Token);
        Assert.Equal("ok", await c.Invoke<string>("JoinRoom", code));

        Assert.Equal("ok", await Act(c, "addCard"));
        Assert.Equal("ok", await Act(b, "addCard"));
        Assert.Equal("ok", await Act(h, "begin"));

        Assert.True((await HubClient.WaitFor(() => Tv(c.LastRoom) is { Stage: "drawing" } v ? v : null)).Drawing!.Participant);
    }

    [Fact]
    public async Task LateJoiner_IsSpectator()
    {
        var (code, h, a, b, _) = await Table();
        await using var _1 = h; await using var _2 = a; await using var _3 = b;
        await Act(a, "addCard");
        await Act(b, "addCard");
        await Act(h, "begin");
        var late = await NewUser();
        await using var c = await HubClient.ConnectAsync(api, late.Token);
        Assert.Equal("ok", await c.Invoke<string>("JoinRoom", code));

        var v = await HubClient.WaitFor(() => Tv(c.LastRoom) is { Stage: "drawing" } x ? x : null);
        Assert.False(v.Drawing!.Participant);
        Assert.Equal("Bu oyunda kartın yok.", await Act(c, "mark", new { card = 0, number = 1 }));
        Assert.Equal("Kartlar kilitlendi.", await Act(c, "addCard"));
    }

    [Fact]
    public async Task Reconnect_MidGame_KeepsCardsAndMarks()
    {
        var (code, h, a, b, ua) = await Table();
        await using var _1 = h; await using var _3 = b;
        await Act(a, "addCard");
        await Act(b, "addCard");
        await Act(h, "begin");
        await HubClient.WaitFor(() => Tv(a.LastRoom) is { Stage: "drawing" } ? a.LastRoom : null);
        await DrawUntil(h, a, d => d.MyCards[0].Marked.Count > 0);
        var before = Tv(a.LastRoom)!.Drawing!.MyCards[0];
        await a.DisposeAsync();
        await HubClient.WaitFor(() => h.LastRoom!.Players.Any(p => p.User.Id == ua.User.Id && !p.Connected) ? h.LastRoom : null);

        await using var again = await HubClient.ConnectAsync(api, ua.Token);
        Assert.Equal("ok", await again.Invoke<string>("JoinRoom", code));

        var after = (await HubClient.WaitFor(() => Tv(again.LastRoom)))!.Drawing!.MyCards[0];
        Assert.Equal(JsonSerializer.Serialize(before.Rows), JsonSerializer.Serialize(after.Rows));
        Assert.Equal(before.Marked, after.Marked);
    }

    [Fact]
    public async Task HostLeaves_NewHostCanDraw()
    {
        var (_, h, a, b, ua) = await Table();
        await using var _2 = a; await using var _3 = b;
        await Act(a, "addCard");
        await Act(b, "addCard");
        await Act(h, "begin");
        await h.Invoke("LeaveRoom");
        await h.DisposeAsync();
        await HubClient.WaitFor(() => a.LastRoom!.Players.Any(p => p.User.Id == ua.User.Id && p.IsHost) ? a.LastRoom : null);

        api.Time.Advance(TimeSpan.FromSeconds(3));
        Assert.Equal("ok", await Act(a, "draw"));
        Assert.True(Tv(await HubClient.WaitFor(() => Tv(a.LastRoom) is { Drawing.Drawn.Count: 1 } ? a.LastRoom : null))!.IsHost);
    }

    [Fact]
    public async Task EndGame_BackToLobby_NoTombalaState()
    {
        var (_, h, a, b, _) = await Table();
        await using var _1 = h; await using var _2 = a; await using var _3 = b;
        await Act(a, "addCard");

        Assert.Equal("ok", await h.Invoke<string>("EndGame"));

        var lobby = await HubClient.WaitFor(() => a.LastRoom is { Phase: "lobby" } r ? r : null);
        Assert.Null(lobby.Game);
        Assert.Equal("tombala", lobby.SelectedGame);
    }
}
