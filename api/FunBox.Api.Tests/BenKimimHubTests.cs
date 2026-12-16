using System.Net.Http.Json;
using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Games.BenKimim;

namespace FunBox.Api.Tests;

[Collection("api")]
public class BenKimimHubTests(ApiFactory api)
{
    private record CodeBody(string Code);

    private Task<AuthResponse> NewUser() => api.RegisterAsync("b" + Guid.NewGuid().ToString("N")[..10]);

    private static BkView? Bv(RoomView? r) => r?.Game is JsonElement g ? g.Deserialize<BkView>(JsonSerializerOptions.Web) : null;

    private static async Task<string> Act(HubClient c, string action, object? payload = null) =>
        await c.Invoke<string>("GameAction", action, JsonSerializer.SerializeToElement(payload ?? new { }));

    /// <summary>The game's JSON without its board, the one place every head may appear.</summary>
    private static string WithoutBoard(RoomView r)
    {
        var o = System.Text.Json.Nodes.JsonNode.Parse(((JsonElement)r.Game!).GetRawText())!.AsObject();
        o.Remove("board");
        return o.ToJsonString();
    }

    private async Task<(HubClient[] C, Guid[] Ids)> Begun()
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
        Assert.True(await clients[0].Invoke<bool>("SelectGame", "ben-kimim"));
        Assert.Equal("ok", await clients[0].Invoke<string>("StartGame"));
        Assert.Equal("ok", await Act(clients[0], "begin"));
        foreach (var c in clients) await HubClient.WaitFor(() => Bv(c.LastRoom) is { Stage: "playing" } v ? v : null);
        return (clients, users.Select(u => u.User.Id).ToArray());
    }

    [Fact]
    public async Task OwnHead_NeverInOwnState()
    {
        var (c, ids) = await Begun();
        await using var _0 = c[0];
        await using var _1 = c[1];
        await using var _2 = c[2];

        for (var i = 0; i < 3; i++)
        {
            var other = Bv(c[(i + 1) % 3].LastRoom)!;
            var head = other.Seats.Single(s => s.User.Id == ids[i]).Avatar!;
            Assert.Equal(head, Bv(c[(i + 2) % 3].LastRoom)!.Seats.Single(s => s.User.Id == ids[i]).Avatar);
            Assert.Contains(head, Bv(c[i].LastRoom)!.Board);
            foreach (var r in c[i].Rooms.Where(r => Bv(r) is { Stage: "playing" }))
                Assert.DoesNotContain($"\"{head}\"", WithoutBoard(r));
        }
    }

    [Fact]
    public async Task GuessResult_HiddenDuringSuspense()
    {
        var (c, ids) = await Begun();
        await using var _0 = c[0];
        await using var _1 = c[1];
        await using var _2 = c[2];
        var who = Bv(c[0].LastRoom)!.TurnUser!.Value;
        var guesser = c[Array.IndexOf(ids, who)];
        var v = Bv(guesser.LastRoom)!;

        Assert.Equal("ok", await Act(guesser, "guess", new { hand = v.Hand, turn = v.Turn, avatar = v.Board[0] }));

        foreach (var x in c)
        {
            await HubClient.WaitFor(() => Bv(x.LastRoom) is { Guess: not null } s ? s : null);
            var r = x.LastRoom!;
            var s = Bv(r)!;
            Assert.Null(s.LastResult);
            Assert.Equal("playing", s.Seats.Single(p => p.User.Id == who).Status);
            var raw = ((JsonElement)r.Game!).GetRawText();
            Assert.DoesNotContain("\"found\"", raw);
            Assert.DoesNotContain("\"out\"", raw);
        }
    }

    [Fact]
    public async Task Flip_RoundTrip()
    {
        var (c, _) = await Begun();
        await using var _0 = c[0];
        await using var _1 = c[1];
        await using var _2 = c[2];
        var v = Bv(c[0].LastRoom)!;
        var avatar = v.Board[^1];

        Assert.Equal("ok", await Act(c[0], "flip", new { hand = v.Hand, avatar, down = true }));

        await HubClient.WaitFor(() => Bv(c[0].LastRoom) is { Down.Count: > 0 } s ? s : null);
        Assert.Equal([avatar], Bv(c[0].LastRoom)!.Down);
        foreach (var x in c.Skip(1))
            foreach (var r in x.Rooms.Where(r => Bv(r) is { Stage: "playing" }))
                Assert.Empty(Bv(r)!.Down);
    }
}
