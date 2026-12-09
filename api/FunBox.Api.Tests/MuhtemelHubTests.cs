using System.Net.Http.Json;
using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Games.KimDahaMuhtemel;

namespace FunBox.Api.Tests;

[Collection("api")]
public class MuhtemelHubTests(ApiFactory api)
{
    private record CodeBody(string Code);

    private Task<AuthResponse> NewUser() => api.RegisterAsync("m" + Guid.NewGuid().ToString("N")[..10]);

    private static MuhtemelView? Mv(RoomView? r) => r?.Game is JsonElement g ? g.Deserialize<MuhtemelView>(JsonSerializerOptions.Web) : null;

    private static string Raw(RoomView r) => r.Game is JsonElement g ? g.GetRawText() : "";

    private static async Task<string> Act(HubClient c, string action, object? payload = null) =>
        await c.Invoke<string>("GameAction", action, JsonSerializer.SerializeToElement(payload ?? new { }));

    /// <summary>Host and two players in a room, the game begun with 10 questions.</summary>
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
        Assert.True(await clients[0].Invoke<bool>("SelectGame", "kim-daha-muhtemel"));
        Assert.Equal("ok", await clients[0].Invoke<string>("StartGame"));
        Assert.Equal("ok", await Act(clients[0], "settings", new { questions = 10, seconds = 10 }));
        Assert.Equal("ok", await Act(clients[0], "begin"));
        foreach (var c in clients) await HubClient.WaitFor(() => Mv(c.LastRoom) is { Stage: "voting" } v ? v : null);
        return (code, clients, users.Select(u => u.User.Id).ToArray());
    }

    [Fact]
    public async Task Voting_TargetsNeverSentOverTheWire()
    {
        var (code, c, ids) = await Begun();
        await using var _0 = c[0];
        await using var _1 = c[1];
        await using var _2 = c[2];
        var watcherUser = await NewUser();
        await using var w = await HubClient.ConnectAsync(api, watcherUser.Token);
        Assert.Equal("ok", await w.Invoke<string>("JoinRoom", code));

        Assert.Equal("ok", await Act(c[0], "vote", new { round = 1, target = ids[2] }));
        foreach (var x in new[] { c[1], c[2], w })
            await HubClient.WaitFor(() => Mv(x.LastRoom) is { } v && v.Voted.Contains(ids[0]) ? v : null);

        foreach (var x in new[] { c[1], c[2], w })
            Assert.All(x.Rooms.Where(r => Mv(r) is { Stage: "voting" }), r =>
            {
                Assert.Null(Mv(r)!.MyVote);
                Assert.Null(Mv(r)!.Result);
                Assert.DoesNotContain("\"target\"", Raw(r));
            });
        Assert.Equal(ids[2], Mv(c[0].LastRoom)!.MyVote);
        Assert.False(Mv(w.LastRoom)!.IsPlayer);

        api.Time.Advance(TimeSpan.FromSeconds(10)); // the game clock closes the voting and reveals the votes
        var result = await HubClient.WaitFor(() => Mv(c[1].LastRoom) is { Stage: "result" } v ? v : null, 10_000);
        Assert.Contains(result.Result!.Votes, r => r.Voter == ids[0] && r.Target == ids[2]);
    }

    [Fact]
    public async Task FullGame_OverTheHub()
    {
        var (_, c, ids) = await Begun();
        await using var _0 = c[0];
        await using var _1 = c[1];
        await using var _2 = c[2];
        var questions = new HashSet<string>();

        for (var round = 1; round <= 10; round++)
        {
            var v = await HubClient.WaitFor(() => Mv(c[1].LastRoom) is { Stage: "voting" } x && x.Round == round ? x : null);
            Assert.StartsWith("Kim ", v.Question);
            Assert.True(questions.Add(v.Question!), "question repeated");
            Assert.Equal("ok", await Act(c[0], "vote", new { round, target = ids[1] }));
            Assert.Equal("ok", await Act(c[1], "vote", new { round, target = ids[0] }));
            Assert.Equal("ok", await Act(c[2], "vote", new { round, target = ids[1] }));
            var r = await HubClient.WaitFor(() => Mv(c[2].LastRoom) is { Stage: "result" } x && x.Round == round ? x : null);
            Assert.Equal([ids[1]], r.Result!.Top);
            Assert.Equal("ok", await Act(c[0], "next", new { round }));
        }

        var end = await HubClient.WaitFor(() => Mv(c[1].LastRoom) is { Stage: "finished" } x ? x : null);
        Assert.Equal([ids[1]], end.Winners);                // Berk +2 each round = 20; Ali and Can +1 = 10
        Assert.Equal(20, end.Players.Single(p => p.User.Id == ids[1]).Total);
        Assert.Equal([new MostLikely(ids[1], 20)], end.MostLikely);
    }
}
