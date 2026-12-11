using System.Net.Http.Json;
using System.Text.Json;
using FunBox.Api.Common;

namespace FunBox.Api.Tests;

[Collection("api")]
public class HubTests(ApiFactory api)
{
    private record CodeBody(string Code);

    private Task<AuthResponse> NewUser() => api.RegisterAsync("h" + Guid.NewGuid().ToString("N")[..10]);

    private async Task<string> CreateRoom(string token)
    {
        var res = await api.CreateAuthedClient(token).PostAsync("/api/rooms", null);
        return (await res.Content.ReadFromJsonAsync<CodeBody>())!.Code;
    }

    private async Task MakeFriends(AuthResponse a, AuthResponse b)
    {
        await api.CreateAuthedClient(a.Token).PostAsJsonAsync("/api/friends/requests", new { userId = b.User.Id });
        await api.CreateAuthedClient(b.Token).PostAsJsonAsync("/api/friends/requests", new { userId = a.User.Id });
    }

    [Fact]
    public async Task JoinRoom_BroadcastsStateToAll()
    {
        var (h, a) = (await NewUser(), await NewUser());
        var code = await CreateRoom(h.Token);
        await using var ch = await HubClient.ConnectAsync(api, h.Token);
        await using var ca = await HubClient.ConnectAsync(api, a.Token);

        Assert.Equal("ok", await ch.Invoke<string>("JoinRoom", code));
        Assert.Equal("ok", await ca.Invoke<string>("JoinRoom", code));

        foreach (var c in new[] { ch, ca })
        {
            var view = await HubClient.WaitFor(() => c.Rooms.LastOrDefault(r => r.Players.Count == 2));
            Assert.True(view.Players.Single(p => p.User.Id == h.User.Id).IsHost);
        }
    }

    [Fact]
    public async Task CreatingNewRoom_UpdatesOldRoomForOthers()
    {
        var (h, a) = (await NewUser(), await NewUser());
        var code = await CreateRoom(h.Token);
        await using var ch = await HubClient.ConnectAsync(api, h.Token);
        await using var ca = await HubClient.ConnectAsync(api, a.Token);
        await ch.Invoke<string>("JoinRoom", code);
        await ca.Invoke<string>("JoinRoom", code);

        await CreateRoom(h.Token);

        var view = await HubClient.WaitFor(() => ca.Rooms.LastOrDefault(r => r.Code == code && r.Players.Count == 1));
        Assert.True(view.Players.Single().IsHost);
        Assert.Equal(a.User.Id, view.Players.Single().User.Id);
    }

    [Fact]
    public async Task RoomState_VersionsIncrease()
    {
        var (h, a) = (await NewUser(), await NewUser());
        var code = await CreateRoom(h.Token);
        await using var ch = await HubClient.ConnectAsync(api, h.Token);
        await using var ca = await HubClient.ConnectAsync(api, a.Token);
        await ch.Invoke<string>("JoinRoom", code);
        await ca.Invoke<string>("JoinRoom", code);
        await HubClient.WaitFor(() => ch.Rooms.LastOrDefault(r => r.Players.Count == 2));

        var versions = ch.Rooms.Select(r => r.Version).ToList();
        Assert.True(versions.Count >= 2);
        Assert.Equal(versions.Distinct().Count(), versions.Count);
        Assert.True(versions.Max() > 0);
    }

    [Fact]
    public async Task JoinRoom_UnknownCode_NotFound()
    {
        var u = await NewUser();
        await using var c = await HubClient.ConnectAsync(api, u.Token);
        Assert.Equal("notFound", await c.Invoke<string>("JoinRoom", "11111111"));
    }

    [Fact]
    public async Task SecondConnection_ReplacesFirst_KeepsSeat()
    {
        var (h, a) = (await NewUser(), await NewUser());
        var code = await CreateRoom(h.Token);
        await using var ch = await HubClient.ConnectAsync(api, h.Token);
        await ch.Invoke<string>("JoinRoom", code);
        var first = await HubClient.ConnectAsync(api, a.Token);
        await first.Invoke<string>("JoinRoom", code);

        await using var second = await HubClient.ConnectAsync(api, a.Token);

        await HubClient.WaitUntil(() => first.ReplacedCount == 1);
        await Task.Delay(500); // let the old connection's disconnect be processed (a wrong one would broadcast)
        var room = await HubClient.WaitFor(() => ch.LastRoom);
        var seat = Assert.Single(room.Players, p => p.User.Id == a.User.Id);
        Assert.True(seat.Connected);
        Assert.Equal(2, room.Players.Count);
        await first.DisposeAsync();
    }

    [Fact]
    public async Task Disconnect_MarksPlayerDisconnected_InState()
    {
        var (h, a) = (await NewUser(), await NewUser());
        var code = await CreateRoom(h.Token);
        await using var ch = await HubClient.ConnectAsync(api, h.Token);
        await ch.Invoke<string>("JoinRoom", code);
        var ca = await HubClient.ConnectAsync(api, a.Token);
        await ca.Invoke<string>("JoinRoom", code);

        await ca.DisposeAsync();

        await HubClient.WaitFor(() => ch.Rooms.LastOrDefault(r =>
            r.Players.Any(p => p.User.Id == a.User.Id && !p.Connected)));
    }

    [Fact]
    public async Task FriendStatus_PushedToFriends_OnConnectAndJoin()
    {
        var (a, b) = (await NewUser(), await NewUser());
        await MakeFriends(a, b);
        var code = await CreateRoom(b.Token);
        await using var ca = await HubClient.ConnectAsync(api, a.Token);

        await using var cb = await HubClient.ConnectAsync(api, b.Token);
        await HubClient.WaitUntil(() => ca.Statuses.Contains((b.User.Id, "online")));
        await cb.Invoke<string>("JoinRoom", code);
        await HubClient.WaitUntil(() => ca.Statuses.Contains((b.User.Id, "inRoom")));

        var list = await api.CreateAuthedClient(a.Token).GetFromJsonAsync<FriendsResponse>("/api/friends");
        Assert.Equal("inRoom", list!.Friends.Single().Status);
    }

    [Fact]
    public async Task Invite_NonFriend_Rejected()
    {
        var (h, x) = (await NewUser(), await NewUser());
        var code = await CreateRoom(h.Token);
        await using var ch = await HubClient.ConnectAsync(api, h.Token);
        await using var cx = await HubClient.ConnectAsync(api, x.Token);
        await ch.Invoke<string>("JoinRoom", code);

        Assert.Equal("notFriend", await ch.Invoke<string>("Invite", x.User.Id));
        await Task.Delay(200);
        Assert.Empty(cx.Invites);
    }

    [Fact]
    public async Task Invite_NotInRoom_Rejected()
    {
        var (h, f) = (await NewUser(), await NewUser());
        await MakeFriends(h, f);
        await using var ch = await HubClient.ConnectAsync(api, h.Token);
        await using var cf = await HubClient.ConnectAsync(api, f.Token);

        Assert.Equal("notInRoom", await ch.Invoke<string>("Invite", f.User.Id));
    }

    [Fact]
    public async Task Invite_Friend_ReceivesInvited_AndAcceptJoins()
    {
        var (h, f) = (await NewUser(), await NewUser());
        await MakeFriends(h, f);
        var code = await CreateRoom(h.Token);
        await using var ch = await HubClient.ConnectAsync(api, h.Token);
        await using var cf = await HubClient.ConnectAsync(api, f.Token);
        await ch.Invoke<string>("JoinRoom", code);

        Assert.Equal("ok", await ch.Invoke<string>("Invite", f.User.Id));
        var invite = await HubClient.WaitFor(() => cf.Invites.FirstOrDefault());
        Assert.Equal(code, invite.RoomCode);
        Assert.Equal(h.User.Id, invite.From.Id);

        var accepted = await cf.Invoke<string>("RespondInvite", invite.Id, true);
        Assert.Equal(code, accepted);
        Assert.Equal("ok", await cf.Invoke<string>("JoinRoom", accepted));
        await HubClient.WaitFor(() => ch.Rooms.LastOrDefault(r => r.Players.Count == 2));
    }

    [Fact]
    public async Task Invite_Offline_Rejected()
    {
        var (h, f) = (await NewUser(), await NewUser());
        await MakeFriends(h, f);
        var code = await CreateRoom(h.Token);
        await using var ch = await HubClient.ConnectAsync(api, h.Token);
        await ch.Invoke<string>("JoinRoom", code);

        Assert.Equal("offline", await ch.Invoke<string>("Invite", f.User.Id));
    }

    [Fact]
    public async Task Invite_Expired_After2Min()
    {
        var (h, f) = (await NewUser(), await NewUser());
        await MakeFriends(h, f);
        var code = await CreateRoom(h.Token);
        await using var ch = await HubClient.ConnectAsync(api, h.Token);
        await using var cf = await HubClient.ConnectAsync(api, f.Token);
        await ch.Invoke<string>("JoinRoom", code);
        await ch.Invoke<string>("Invite", f.User.Id);
        var invite = await HubClient.WaitFor(() => cf.Invites.FirstOrDefault());

        api.Time.Advance(TimeSpan.FromMinutes(2));

        Assert.Equal("expired", await cf.Invoke<string>("RespondInvite", invite.Id, true));
    }

    [Fact]
    public async Task RespondInvite_SomeoneElsesInvite_Expired()
    {
        var (h, f, x) = (await NewUser(), await NewUser(), await NewUser());
        await MakeFriends(h, f);
        var code = await CreateRoom(h.Token);
        await using var ch = await HubClient.ConnectAsync(api, h.Token);
        await using var cf = await HubClient.ConnectAsync(api, f.Token);
        await using var cx = await HubClient.ConnectAsync(api, x.Token);
        await ch.Invoke<string>("JoinRoom", code);
        await ch.Invoke<string>("Invite", f.User.Id);
        var invite = await HubClient.WaitFor(() => cf.Invites.FirstOrDefault());

        Assert.Equal("expired", await cx.Invoke<string>("RespondInvite", invite.Id, true));
    }

    [Fact]
    public async Task FriendRequest_PushedToTarget_WhenOnline()
    {
        var (a, b) = (await NewUser(), await NewUser());
        await using var cb = await HubClient.ConnectAsync(api, b.Token);

        await api.CreateAuthedClient(a.Token).PostAsJsonAsync("/api/friends/requests", new { userId = b.User.Id });

        var req = await HubClient.WaitFor(() => cb.Requests.FirstOrDefault());
        Assert.Equal(a.User.Id, req.From.Id);
    }

    [Fact]
    public async Task GameAction_RoutedToSession_AndPerUserViewsSent()
    {
        var (h, a) = (await NewUser(), await NewUser());
        var code = await CreateRoom(h.Token);
        await using var ch = await HubClient.ConnectAsync(api, h.Token);
        await using var ca = await HubClient.ConnectAsync(api, a.Token);
        await ch.Invoke<string>("JoinRoom", code);
        await ca.Invoke<string>("JoinRoom", code);

        Assert.True(await ch.Invoke<bool>("SelectGame", "fake"));
        Assert.Equal("ok", await ch.Invoke<string>("StartGame"));
        Assert.Equal("ok", await ca.Invoke<string>("GameAction", "poke", Empty));

        foreach (var (c, u) in new[] { (ch, h), (ca, a) })
        {
            var view = await HubClient.WaitFor(() => c.Rooms.LastOrDefault(r =>
                r.Game is JsonElement g && g.GetProperty("actions").GetInt32() == 1));
            var game = (JsonElement)view.Game!;
            Assert.Equal(u.User.Id, game.GetProperty("me").GetGuid());
            Assert.Equal("playing", view.Phase);
        }
    }

    [Fact]
    public async Task StartGame_NonHost_ReturnsMessage()
    {
        var (h, a) = (await NewUser(), await NewUser());
        var code = await CreateRoom(h.Token);
        await using var ch = await HubClient.ConnectAsync(api, h.Token);
        await using var ca = await HubClient.ConnectAsync(api, a.Token);
        await ch.Invoke<string>("JoinRoom", code);
        await ca.Invoke<string>("JoinRoom", code);
        await ch.Invoke<bool>("SelectGame", "fake");

        Assert.Equal("Oyunu yalnızca oda sahibi başlatabilir.",
            await ca.Invoke<string>("StartGame"));
    }

    [Fact]
    public async Task GameAsset_AsksTheSession()
    {
        var (ch, ca, h, a) = await PlayingFakeGame();
        await using var _h = ch;
        await using var _a = ca;
        var mine = await ca.Invoke<JsonElement?>("GameAsset", "mine");
        Assert.Equal(a.User.Id, mine!.Value.GetProperty("owner").GetGuid());
        Assert.Null(await ca.Invoke<JsonElement?>("GameAsset", "other"));
    }

    [Fact]
    public async Task GameAsset_NotInRoom_Null()
    {
        var u = await NewUser();
        await using var c = await HubClient.ConnectAsync(api, u.Token);
        Assert.Null(await c.Invoke<JsonElement?>("GameAsset", "mine"));
    }

    [Fact]
    public async Task LargeMessage_Accepted()
    {
        var (ch, ca, _, _) = await PlayingFakeGame();
        await using var _h = ch;
        await using var _a = ca;
        var big = JsonSerializer.SerializeToElement(new { text = new string('x', 300 * 1024) });
        Assert.Equal("ok", await ca.Invoke<string>("GameAction", "poke", big));
    }

    private static readonly JsonElement Empty = JsonDocument.Parse("{}").RootElement;

    private async Task<(HubClient host, HubClient other, AuthResponse h, AuthResponse a)> PlayingFakeGame()
    {
        var (h, a) = (await NewUser(), await NewUser());
        var code = await CreateRoom(h.Token);
        var ch = await HubClient.ConnectAsync(api, h.Token);
        var ca = await HubClient.ConnectAsync(api, a.Token);
        await ch.Invoke<string>("JoinRoom", code);
        await ca.Invoke<string>("JoinRoom", code);
        Assert.True(await ch.Invoke<bool>("SelectGame", "fake"));
        Assert.Equal("ok", await ch.Invoke<string>("StartGame"));
        await HubClient.WaitFor(() => ca.Rooms.LastOrDefault(r => r.Phase == "playing"));
        return (ch, ca, h, a);
    }

    [Fact]
    public async Task GameAction_Error_ReturnsMessage_NoBroadcast()
    {
        var (ch, ca, _, _) = await PlayingFakeGame();
        await using var _h = ch; await using var _a = ca;
        var before = ca.Rooms.Count;

        Assert.Equal("Olmaz.", await ca.Invoke<string>("GameAction", "bad", Empty));
        await Task.Delay(300);

        Assert.Equal(before, ca.Rooms.Count);
    }

    [Fact]
    public async Task FinishedSession_PhaseFinished_HostEndsToLobby()
    {
        var (ch, ca, _, _) = await PlayingFakeGame();
        await using var _h = ch; await using var _a = ca;

        Assert.Equal("ok", await ca.Invoke<string>("GameAction", "finish", Empty));
        await HubClient.WaitFor(() => ca.Rooms.LastOrDefault(r => r.Phase == "finished"));

        Assert.Equal("Oyunu yalnızca oda sahibi bitirebilir.", await ca.Invoke<string>("EndGame"));
        Assert.Equal("ok", await ch.Invoke<string>("EndGame"));
        var lobby = await HubClient.WaitFor(() => ca.Rooms.LastOrDefault(r => r.Phase == "lobby" && r.Version > 0 && r.Game is null && ca.Rooms.Any(x => x.Phase == "finished")));
        Assert.Equal("fake", lobby.SelectedGame);
    }

    [Fact]
    public async Task HostCanEndRunningGame()
    {
        var (ch, ca, _, _) = await PlayingFakeGame();
        await using var _h = ch; await using var _a = ca;

        Assert.Equal("ok", await ch.Invoke<string>("EndGame"));

        await HubClient.WaitFor(() => ca.Rooms.LastOrDefault() is { Phase: "lobby" } r ? r : null);
    }

    [Fact]
    public async Task TickingSession_IsBroadcastWithoutAnyAction()
    {
        var (ch, ca, _, _) = await PlayingFakeGame();
        await using var _h = ch; await using var _a = ca;
        Assert.Equal("ok", await ca.Invoke<string>("GameAction", "tickme", Empty));
        var after = (await HubClient.WaitFor(() => ca.Rooms.LastOrDefault(r => r.Game is JsonElement g && g.GetProperty("actions").GetInt32() == 1))).Version;

        api.Time.Advance(TimeSpan.FromSeconds(1));

        await HubClient.WaitFor(() => ca.Rooms.LastOrDefault(r => r.Version > after));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1234567")]
    [InlineData("12345678 ")]
    [InlineData("abcdefgh")]
    public async Task JoinRoom_MalformedCode_NotFound(string? code)
    {
        var u = await NewUser();
        await using var c = await HubClient.ConnectAsync(api, u.Token);
        Assert.Equal("notFound", await c.Invoke<string>("JoinRoom", code));
    }

    [Fact]
    public async Task JoinRoom_TooManyAttempts_Refused()
    {
        var u = await NewUser();
        await using var c = await HubClient.ConnectAsync(api, u.Token);
        for (var i = 0; i < 30; i++) Assert.Equal("notFound", await c.Invoke<string>("JoinRoom", "10000000"));

        Assert.Equal("tooMany", await c.Invoke<string>("JoinRoom", "10000000"));
    }

    [Fact]
    public async Task SelectGame_Null_False()
    {
        var h = await NewUser();
        var code = await CreateRoom(h.Token);
        await using var c = await HubClient.ConnectAsync(api, h.Token);
        await c.Invoke<string>("JoinRoom", code);
        Assert.False(await c.Invoke<bool>("SelectGame", (object?)null));
    }
}
