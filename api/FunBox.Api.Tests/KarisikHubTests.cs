using System.Net.Http.Json;
using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Games.KarisikKelimeler;

namespace FunBox.Api.Tests;

[Collection("api")]
public class KarisikHubTests(ApiFactory api)
{
    private record CodeBody(string Code);

    /// <summary>The pool has no two words with the same letters, so the scrambled letters name the word.</summary>
    private static readonly Dictionary<string, string> ByLetters =
        JsonSerializer.Deserialize<List<string>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "karisik-kelimeler.tr.json")))!
            .ToDictionary(w => new string(w.Order().ToArray()));

    private static string Solve(KarisikView v) => ByLetters[new string(v.Scrambled!.Order().ToArray())];

    private Task<AuthResponse> NewUser() => api.RegisterAsync("k" + Guid.NewGuid().ToString("N")[..10]);

    private static KarisikView? Kv(RoomView? r) => r?.Game is JsonElement g ? g.Deserialize<KarisikView>(JsonSerializerOptions.Web) : null;

    private static string Raw(RoomView r) => r.Game is JsonElement g ? g.GetRawText() : "";

    private static async Task<string> Act(HubClient c, string action, object? payload = null) =>
        await c.Invoke<string>("GameAction", action, JsonSerializer.SerializeToElement(payload ?? new { }));

    /// <summary>Host and two players in a room, the game begun with 10 words.</summary>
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
        Assert.True(await clients[0].Invoke<bool>("SelectGame", "karisik-kelimeler"));
        Assert.Equal("ok", await clients[0].Invoke<string>("StartGame"));
        Assert.Equal("ok", await Act(clients[0], "settings", new { words = 10 }));
        Assert.Equal("ok", await Act(clients[0], "begin"));
        foreach (var c in clients) await HubClient.WaitFor(() => Kv(c.LastRoom) is { Stage: "playing" } v ? v : null);
        return (code, clients, users.Select(u => u.User.Id).ToArray());
    }

    [Fact]
    public async Task Playing_WordNeverSentOverTheWire()
    {
        var (code, c, ids) = await Begun();
        await using var _0 = c[0];
        await using var _1 = c[1];
        await using var _2 = c[2];
        var watcherUser = await NewUser();
        await using var w = await HubClient.ConnectAsync(api, watcherUser.Token);
        Assert.Equal("ok", await w.Invoke<string>("JoinRoom", code));

        Assert.Equal("ok", await Act(c[1], "guess", new { round = 1, text = "zzzz" }));
        foreach (var x in new[] { c[0], c[2], w })
            await HubClient.WaitFor(() => Kv(x.LastRoom) is { } v && v.Feed.Count == 1 ? v : null);
        foreach (var x in new[] { c[0], c[1], c[2], w })
            Assert.All(x.Rooms.Where(r => Kv(r) is { Stage: "playing" }), r => Assert.Contains("\"hint\":null", Raw(r)));

        api.Time.Advance(TimeSpan.FromSeconds(25)); // the game clock shows the hint
        await HubClient.WaitFor(() => Kv(w.LastRoom) is { Hint: not null } v ? v : null, 10_000);
        api.Time.Advance(TimeSpan.FromSeconds(20)); // and ends the round
        var over = await HubClient.WaitFor(() => Kv(c[2].LastRoom) is { Stage: "roundOver" } v ? v : null, 10_000);
        var word = over.Word!;
        Assert.Equal(word[..1], over.Hint);

        foreach (var x in new[] { c[0], c[1], c[2], w })
            Assert.All(x.Rooms.Where(r => Kv(r) is { Stage: "playing" }), r => Assert.DoesNotContain($"\"{word}\"", Raw(r)));
    }

    [Fact]
    public async Task FullGame_OverTheHub()
    {
        var (_, c, ids) = await Begun();
        await using var _0 = c[0];
        await using var _1 = c[1];
        await using var _2 = c[2];
        var expected = 0;

        for (var round = 1; round <= 10; round++)
        {
            var v = await HubClient.WaitFor(() => Kv(c[1].LastRoom) is { Stage: "playing" } x && x.Round == round ? x : null);
            if (round % 2 == 1)
            {
                var word = Solve(v);
                Assert.Equal("ok", await Act(c[1], "guess", new { round, text = word }));
                expected += word.Length;
                var over = await HubClient.WaitFor(() => Kv(c[2].LastRoom) is { Stage: "roundOver" } x && x.Round == round ? x : null);
                Assert.Equal(new Solved(ids[1], word.Length), over.Solved);
                Assert.Contains(over.Feed, f => f.Correct && f.User == ids[1] && f.Text == word);
            }
            else
            {
                api.Time.Advance(TimeSpan.FromSeconds(45));
                var over = await HubClient.WaitFor(() => Kv(c[2].LastRoom) is { Stage: "roundOver" } x && x.Round == round ? x : null, 10_000);
                Assert.Null(over.Solved);
            }
            Assert.Equal("ok", await Act(c[0], "next", new { round }));
        }

        var end = await HubClient.WaitFor(() => Kv(c[2].LastRoom) is { Stage: "finished" } x ? x : null);
        Assert.Equal([ids[1]], end.Winners);
        Assert.Equal(expected, end.Players.Single(p => p.User.Id == ids[1]).Total);
    }
}
