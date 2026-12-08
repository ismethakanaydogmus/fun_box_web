using System.Net;
using System.Net.Http.Json;
using FunBox.Api.Common;
using Microsoft.Extensions.DependencyInjection;

namespace FunBox.Api.Tests;

[Collection("api")]
public class FriendTests(ApiFactory api)
{
    private record ResultBody(string Result);

    private async Task<(HttpClient c, UserDto u)> NewUser()
    {
        var reg = await api.RegisterAsync("f" + Guid.NewGuid().ToString("N")[..10]);
        return (api.CreateAuthedClient(reg.Token), reg.User);
    }

    private static async Task<string> Send(HttpClient c, UserDto to)
    {
        var res = await c.PostAsJsonAsync("/api/friends/requests", new { username = to.Username, tag = to.Tag });
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<ResultBody>())!.Result;
    }

    private static async Task<FriendsResponse> List(HttpClient c) =>
        (await c.GetFromJsonAsync<FriendsResponse>("/api/friends"))!;

    [Fact]
    public async Task SendByNameAndTag_CreatesIncomingForTarget()
    {
        var (a, ua) = await NewUser();
        var (b, ub) = await NewUser();

        var result = await Send(a, ub);

        Assert.Equal("Sent", result);
        var incoming = Assert.Single((await List(b)).Incoming);
        Assert.Equal(ua.Id, incoming.From.Id);
        Assert.Equal(ub.Id, Assert.Single((await List(a)).Outgoing).To.Id);
    }

    [Fact]
    public async Task SendByNameAndTag_NameIsCaseInsensitive()
    {
        var (a, _) = await NewUser();
        var (_, ub) = await NewUser();

        var res = await a.PostAsJsonAsync("/api/friends/requests", new { username = ub.Username.ToUpperInvariant(), tag = ub.Tag });

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task SendByNameAndTag_WrongTag_Returns404()
    {
        var (a, _) = await NewUser();
        var (_, ub) = await NewUser();
        var wrong = ub.Tag == 9999 ? 1000 : ub.Tag + 1;

        var res = await a.PostAsJsonAsync("/api/friends/requests", new { username = ub.Username, tag = wrong });

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task SendByUserId_Works()
    {
        var (a, _) = await NewUser();
        var (_, ub) = await NewUser();

        var res = await a.PostAsJsonAsync("/api/friends/requests", new { userId = ub.Id });

        Assert.Equal("Sent", (await res.Content.ReadFromJsonAsync<ResultBody>())!.Result);
    }

    [Fact]
    public async Task SendToSelf_Returns400()
    {
        var (a, ua) = await NewUser();
        var res = await a.PostAsJsonAsync("/api/friends/requests", new { username = ua.Username, tag = ua.Tag });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Accept_MakesBothFriends()
    {
        var (a, ua) = await NewUser();
        var (b, ub) = await NewUser();
        await Send(a, ub);
        var req = Assert.Single((await List(b)).Incoming);

        var res = await b.PostAsync($"/api/friends/requests/{req.Id}/accept", null);

        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
        var la = await List(a);
        var lb = await List(b);
        Assert.Equal(ub.Id, Assert.Single(la.Friends).User.Id);
        Assert.Equal(ua.Id, Assert.Single(lb.Friends).User.Id);
        Assert.Empty(la.Outgoing);
        Assert.Empty(lb.Incoming);
        Assert.Equal("offline", la.Friends[0].Status);
    }

    [Fact]
    public async Task Decline_RemovesRequest_NoFriendship()
    {
        var (a, _) = await NewUser();
        var (b, ub) = await NewUser();
        await Send(a, ub);
        var req = Assert.Single((await List(b)).Incoming);

        var res = await b.PostAsync($"/api/friends/requests/{req.Id}/decline", null);

        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
        Assert.Empty((await List(b)).Incoming);
        Assert.Empty((await List(a)).Friends);
    }

    [Fact]
    public async Task ReversePending_BecomesFriendsImmediately()
    {
        var (a, ua) = await NewUser();
        var (b, ub) = await NewUser();
        await Send(a, ub);

        var result = await Send(b, ua);

        Assert.Equal("BecameFriends", result);
        Assert.Single((await List(a)).Friends);
        Assert.Empty((await List(a)).Outgoing);
    }

    [Fact]
    public async Task SendToFriend_ReturnsAlreadyFriends()
    {
        var (a, ua) = await NewUser();
        var (b, ub) = await NewUser();
        await Send(a, ub);
        await Send(b, ua);

        Assert.Equal("AlreadyFriends", await Send(a, ub));
    }

    [Fact]
    public async Task DuplicateSend_ReturnsAlreadyPending()
    {
        var (a, _) = await NewUser();
        var (_, ub) = await NewUser();
        await Send(a, ub);

        Assert.Equal("AlreadyPending", await Send(a, ub));
    }

    [Fact]
    public async Task Remove_UnfriendsBothSides()
    {
        var (a, ua) = await NewUser();
        var (b, ub) = await NewUser();
        await Send(a, ub);
        await Send(b, ua);

        var res = await b.DeleteAsync($"/api/friends/{ua.Id}");

        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
        Assert.Empty((await List(a)).Friends);
        Assert.Empty((await List(b)).Friends);
    }

    [Fact]
    public async Task CrossedRequests_AcceptingSecond_RemovesIt()
    {
        var (a, ua) = await NewUser();
        var (b, ub) = await NewUser();
        // Simulate two requests created at the same instant in both directions.
        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FunBox.Api.Data.AppDbContext>();
            db.FriendRequests.Add(new() { Id = Guid.NewGuid(), FromId = ua.Id, ToId = ub.Id, CreatedAt = DateTimeOffset.UtcNow });
            db.FriendRequests.Add(new() { Id = Guid.NewGuid(), FromId = ub.Id, ToId = ua.Id, CreatedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
        }
        var toB = Assert.Single((await List(b)).Incoming);
        var toA = Assert.Single((await List(a)).Incoming);

        await b.PostAsync($"/api/friends/requests/{toB.Id}/accept", null);
        var second = await a.PostAsync($"/api/friends/requests/{toA.Id}/accept", null);

        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Empty((await List(a)).Incoming);
        Assert.Empty((await List(a)).Outgoing);
        Assert.Single((await List(a)).Friends);
    }

    [Fact]
    public async Task AcceptOthersRequest_Returns404()
    {
        var (a, _) = await NewUser();
        var (b, ub) = await NewUser();
        var (c, _) = await NewUser();
        await Send(a, ub);
        var req = Assert.Single((await List(b)).Incoming);

        var res = await c.PostAsync($"/api/friends/requests/{req.Id}/accept", null);

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        Assert.Single((await List(b)).Incoming);
    }
}
