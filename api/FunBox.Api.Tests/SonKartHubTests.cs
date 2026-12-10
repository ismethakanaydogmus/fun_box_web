using System.Net.Http.Json;
using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Games.SonKart;

namespace FunBox.Api.Tests;

[Collection("api")]
public class SonKartHubTests(ApiFactory api)
{
    private record CodeBody(string Code);

    private Task<AuthResponse> NewUser() => api.RegisterAsync("s" + Guid.NewGuid().ToString("N")[..10]);

    private static SonKartView? Sv(RoomView? r) => r?.Game is JsonElement g ? g.Deserialize<SonKartView>(JsonSerializerOptions.Web) : null;

    private static async Task<string> Act(HubClient c, string action, object? payload = null) =>
        await c.Invoke<string>("GameAction", action, JsonSerializer.SerializeToElement(payload ?? new { }));

    /// <summary>Every card object (anything with a "kind") anywhere in the game's JSON.</summary>
    private static IEnumerable<int> CardIds(JsonElement e)
    {
        if (e.ValueKind == JsonValueKind.Object)
        {
            if (e.TryGetProperty("kind", out _) && e.TryGetProperty("id", out var id)) yield return id.GetInt32();
            foreach (var p in e.EnumerateObject())
                foreach (var i in CardIds(p.Value)) yield return i;
        }
        else if (e.ValueKind == JsonValueKind.Array)
            foreach (var x in e.EnumerateArray())
                foreach (var i in CardIds(x)) yield return i;
    }

    private async Task<(string Code, HubClient[] C, Guid[] Ids)> Begun()
    {
        var users = new[] { await NewUser(), await NewUser(), await NewUser() };
        var res = await api.CreateAuthedClient(users[0].Token).PostAsync("/api/rooms", null);
        var code = (await res.Content.ReadFromJsonAsync<CodeBody>())!.Code;
        var clients = new HubClient[3];
        for (var i = 0; i < 3; i++)
        {
            clients[i] = await HubClient.ConnectAsync(api, users[i].Token);
            Assert.Equal("ok", await clients[i].Invoke<string>("JoinRoom", code));
        }
        Assert.True(await clients[0].Invoke<bool>("SelectGame", "son-kart"));
        Assert.Equal("ok", await clients[0].Invoke<string>("StartGame"));
        Assert.Equal("ok", await Act(clients[0], "begin"));
        foreach (var c in clients) await HubClient.WaitFor(() => Sv(c.LastRoom) is { Stage: "playing" } v ? v : null);
        return (code, clients, users.Select(u => u.User.Id).ToArray());
    }

    [Fact]
    public async Task Hands_NeverSentToOthers()
    {
        var (code, c, ids) = await Begun();
        await using var _0 = c[0];
        await using var _1 = c[1];
        await using var _2 = c[2];
        var watcherUser = await NewUser();
        await using var w = await HubClient.ConnectAsync(api, watcherUser.Token);
        Assert.Equal("ok", await w.Invoke<string>("JoinRoom", code));
        await HubClient.WaitFor(() => Sv(w.LastRoom) is { Stage: "playing" } v ? v : null);

        // Someone moves, so everyone gets a few states.
        var turn = c[Array.IndexOf(ids, Sv(c[0].LastRoom)!.TurnUser!.Value)];
        var tv = Sv(turn.LastRoom)!;
        Assert.Equal("ok", await Act(turn, "draw", new { hand = tv.HandNo, turn = tv.Turn }));
        foreach (var x in c.Append(w)) await HubClient.WaitFor(() => Sv(x.LastRoom) is { LastMove: not null } v ? v : null);

        foreach (var x in c.Append(w))
            foreach (var r in x.Rooms.Where(r => Sv(r) is { Stage: "playing" }))
            {
                var v = Sv(r)!;
                var allowed = v.Hand.Select(h => h.Id).Concat(v.Under.Select(u => u.Id)).Append(v.Top!.Id)
                    .Concat(v.LastMove is { Kind: "play", Card: { } m } ? [m.Id] : []).ToHashSet();
                Assert.Subset(allowed, CardIds((JsonElement)r.Game!).ToHashSet());
            }
        Assert.Empty(Sv(w.LastRoom)!.Hand);
        var hands = c.Select(x => Sv(x.LastRoom)!.Hand.Select(h => h.Id).ToHashSet()).ToList();
        Assert.Empty(hands[0].Intersect(hands[1]));
        Assert.Empty(hands[1].Intersect(hands[2]));
    }

    [Fact]
    public async Task Play_OverTheHub_Broadcasts()
    {
        var (_, c, ids) = await Begun();
        await using var _0 = c[0];
        await using var _1 = c[1];
        await using var _2 = c[2];
        var who = Sv(c[0].LastRoom)!.TurnUser!.Value;
        var turn = c[Array.IndexOf(ids, who)];
        var v = Sv(turn.LastRoom)!;
        if (v.Penalty > 0 || v.Playable.Count == 0)
            Assert.Equal("ok", await Act(turn, "draw", new { hand = v.HandNo, turn = v.Turn }));
        else
        {
            var card = v.Playable[0];
            Assert.Equal("ok", await Act(turn, "play", new { hand = v.HandNo, turn = v.Turn, card, color = "cuha" }));
            foreach (var x in c)
                await HubClient.WaitFor(() => Sv(x.LastRoom) is { } s && s.Top!.Id == card ? s : null);
        }
        foreach (var x in c) await HubClient.WaitFor(() => Sv(x.LastRoom) is { } s && s.LastMove?.User == who ? s : null);
    }
}
