using System.Net.Http.Json;
using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Games.CizGecir;

namespace FunBox.Api.Tests;

[Collection("api")]
public class CizGecirHubTests(ApiFactory api)
{
    private record CodeBody(string Code);

    private Task<AuthResponse> NewUser() => api.RegisterAsync("c" + Guid.NewGuid().ToString("N")[..10]);

    private static CizView? Cv(RoomView? r) => r?.Game is JsonElement g ? g.Deserialize<CizView>(JsonSerializerOptions.Web) : null;

    private static async Task<string> Act(HubClient c, string action, object? payload = null) =>
        await c.Invoke<string>("GameAction", action, JsonSerializer.SerializeToElement(payload ?? new { }));

    private async Task<HubClient[]> Begun()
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
        Assert.True(await clients[0].Invoke<bool>("SelectGame", "ciz-gecir"));
        Assert.Equal("ok", await clients[0].Invoke<string>("StartGame"));
        Assert.Equal("ok", await Act(clients[0], "begin"));
        foreach (var c in clients) await HubClient.WaitFor(() => Cv(c.LastRoom) is { Stage: "playing" } v ? v : null);
        return clients;
    }

    private static async Task WaitStep(HubClient[] cs, int step)
    {
        foreach (var c in cs) await HubClient.WaitFor(() => Cv(c.LastRoom) is { } v && v.Step == step ? v : null);
    }

    private static object Lines(int count) => new
    {
        ops = Enumerable.Range(0, count).Select(i => new { t = "s", c = i % 18, w = i % 4, p = new[] { 100, 100, 700, 700, i % 800, 400, 200, 600, 300, 300, 500, 500 } }).ToArray(),
    };

    [Fact]
    public async Task Drawings_NeverLeak()
    {
        var c = await Begun();
        await using var _0 = c[0];
        await using var _1 = c[1];
        await using var _2 = c[2];
        for (var i = 0; i < 3; i++) Assert.Equal("ok", await Act(c[i], "submit", new { step = 0, text = $"cümle {i}" }));
        await WaitStep(c, 1);
        for (var i = 0; i < 3; i++) Assert.Equal("ok", await Act(c[i], "submit", new { step = 1, drawing = Lines(5) }));
        await WaitStep(c, 2);

        foreach (var x in c)
            foreach (var r in x.Rooms.Where(r => r.Game is JsonElement))
                Assert.DoesNotContain("\"ops\"", ((JsonElement)r.Game!).GetRawText());

        // Each player gets only the drawing that came to them (and their own).
        var all = new HashSet<string>();
        var prompts = c.Select(x => Cv(x.LastRoom)!.Task!.Prompt!.DrawingId!).ToArray();
        foreach (var p in prompts) all.Add(p);
        Assert.Equal(3, all.Count);
        // Each drawing reaches exactly two people: who drew it and who has to describe it.
        var seenBy = all.ToDictionary(id => id, _ => 0);
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(5, (await c[i].Invoke<JsonElement?>("GameAsset", prompts[i]))!.Value.GetProperty("ops").GetArrayLength());
            foreach (var id in all)
                if (await c[i].Invoke<JsonElement?>("GameAsset", id) is not null) seenBy[id]++;
        }
        Assert.All(seenBy.Values, n => Assert.Equal(2, n));
    }

    [Fact]
    public async Task LargeDrawing_Accepted()
    {
        var c = await Begun();
        await using var _0 = c[0];
        await using var _1 = c[1];
        await using var _2 = c[2];
        for (var i = 0; i < 3; i++) Assert.Equal("ok", await Act(c[i], "submit", new { step = 0, text = $"cümle {i}" }));
        await WaitStep(c, 1);
        var big = Lines(2900);
        Assert.True(JsonSerializer.Serialize(big).Length > 190 * 1024);
        Assert.Equal("ok", await Act(c[0], "submit", new { step = 1, drawing = big }));
        var mine = await HubClient.WaitFor(() => Cv(c[0].LastRoom)?.Task?.DrawingId);
        var back = await c[0].Invoke<JsonElement?>("GameAsset", mine);
        Assert.Equal(2900, back!.Value.GetProperty("ops").GetArrayLength());
    }
}
