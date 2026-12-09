using System.Net.Http.Json;
using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Games.IsimSehir;

namespace FunBox.Api.Tests;

[Collection("api")]
public class IsimSehirHubTests(ApiFactory api)
{
    private record CodeBody(string Code);

    private Task<AuthResponse> NewUser() => api.RegisterAsync("i" + Guid.NewGuid().ToString("N")[..10]);

    private static IsimSehirView? Iv(RoomView? r) => r?.Game is JsonElement g ? g.Deserialize<IsimSehirView>(JsonSerializerOptions.Web) : null;

    private static async Task<string> Act(HubClient c, string action, object? payload = null) =>
        await c.Invoke<string>("GameAction", action, JsonSerializer.SerializeToElement(payload ?? new { }));

    /// <summary>Host and one player, İsim Şehir begun with three categories.</summary>
    private async Task<(string Code, HubClient H, HubClient B)> Begun()
    {
        var (h, b) = (await NewUser(), await NewUser());
        var res = await api.CreateAuthedClient(h.Token).PostAsync("/api/rooms", null);
        var code = (await res.Content.ReadFromJsonAsync<CodeBody>())!.Code;
        var ch = await HubClient.ConnectAsync(api, h.Token);
        var cb = await HubClient.ConnectAsync(api, b.Token);
        Assert.Equal("ok", await ch.Invoke<string>("JoinRoom", code));
        Assert.Equal("ok", await cb.Invoke<string>("JoinRoom", code));
        Assert.True(await ch.Invoke<bool>("SelectGame", "isim-sehir"));
        Assert.Equal("ok", await ch.Invoke<string>("StartGame"));
        Assert.Equal("ok", await Act(ch, "settings", new { categories = new[] { "isim", "sehir", "ulke" }, rounds = 5, seconds = 60, hardLetters = Array.Empty<string>() }));
        Assert.Equal("ok", await Act(ch, "begin"));
        await HubClient.WaitFor(() => Iv(cb.LastRoom) is { Stage: "writing" } v ? v : null);
        return (code, ch, cb);
    }

    [Fact]
    public async Task Writing_OtherAnswersNeverSentOverTheWire()
    {
        var (code, h, b) = await Begun();
        await using var _h = h;
        await using var _b = b;
        var watcherUser = await NewUser();
        await using var w = await HubClient.ConnectAsync(api, watcherUser.Token);
        Assert.Equal("ok", await w.Invoke<string>("JoinRoom", code));

        var view = Iv(h.LastRoom)!;
        var secret = view.Letter + "gizlicevap" + Random.Shared.Next(1000, 9999);
        Assert.Equal("ok", await Act(h, "answer", new { round = 1, category = "isim", text = secret }));
        await HubClient.WaitFor(() => Iv(b.LastRoom) is { } v && v.Filled.GetValueOrDefault(view.Players[0].User.Id) == 1 ? v : null);
        await HubClient.WaitFor(() => Iv(w.LastRoom) is { } v && v.Filled.Values.Sum() == 1 ? v : null);

        foreach (var c in new[] { b, w })
            Assert.All(c.Rooms, r => Assert.DoesNotContain(secret, r.Game is JsonElement g ? g.GetRawText() : ""));
        Assert.False(Iv(w.LastRoom)!.IsPlayer);

        api.Time.Advance(TimeSpan.FromSeconds(60)); // the game clock locks the round and reveals the answers
        var scoring = await HubClient.WaitFor(() => Iv(b.LastRoom) is { Stage: "scoring" } v ? v : null, 10_000);
        Assert.Contains(scoring.Board!.Single(x => x.Category == "isim").Rows, r => r.Text == secret);
    }

    [Fact]
    public async Task FullRound_OverTheHub()
    {
        var (_, h, b) = await Begun();
        await using var _h = h;
        await using var _b = b;
        var letter = Iv(h.LastRoom)!.Letter!.Value;
        foreach (var c in new[] { "isim", "sehir", "ulke" })
            Assert.Equal("ok", await Act(h, "answer", new { round = 1, category = c, text = letter + "kelime" + c }));

        Assert.Equal("ok", await Act(h, "done", new { round = 1 }));
        var final = await HubClient.WaitFor(() => Iv(b.LastRoom) is { Final: true } v ? v : null);
        Assert.InRange(final.RemainingMs, 9_000, 10_000);

        api.Time.Advance(TimeSpan.FromSeconds(10));
        await HubClient.WaitFor(() => Iv(h.LastRoom) is { Stage: "scoring" } v ? v : null, 10_000);
        foreach (var c in new[] { "isim", "sehir", "ulke" })
            Assert.Equal("ok", await Act(h, "score", new { round = 1, category = c, points = 10 }));
        Assert.Equal("ok", await Act(h, "finishScoring", new { round = 1 }));
        Assert.Equal("ok", await Act(b, "finishScoring", new { round = 1 }));

        var result = await HubClient.WaitFor(() => Iv(b.LastRoom) is { Stage: "result" } v ? v : null);
        Assert.Equal(30, result.Players[0].Total);
        Assert.Equal("ok", await Act(h, "next"));
        await HubClient.WaitFor(() => Iv(b.LastRoom) is { Stage: "writing", Round: 2 } v ? v : null);
    }
}
