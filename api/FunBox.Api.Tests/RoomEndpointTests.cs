using System.Net;
using System.Net.Http.Json;
using FunBox.Api.Rooms;
using Microsoft.Extensions.DependencyInjection;

namespace FunBox.Api.Tests;

[Collection("api")]
public class RoomEndpointTests(ApiFactory api)
{
    private record CodeBody(string Code);

    [Fact]
    public async Task CreateRoom_ReturnsEightDigitCode_HostIsCaller()
    {
        var reg = await api.RegisterAsync("r" + Guid.NewGuid().ToString("N")[..10]);

        var res = await api.CreateAuthedClient(reg.Token).PostAsync("/api/rooms", null);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var code = (await res.Content.ReadFromJsonAsync<CodeBody>())!.Code;
        Assert.Matches("^[0-9]{8}$", code);
        var room = api.Services.GetRequiredService<RoomManager>().Get(code)!;
        Assert.Equal(reg.User.Id, room.HostId);
    }

    [Fact]
    public async Task CreateRoom_Unauthenticated_Returns401()
    {
        var res = await api.NewClient().PostAsync("/api/rooms", null);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task CleanupService_ClosesAbandonedRoom()
    {
        var reg = await api.RegisterAsync("r" + Guid.NewGuid().ToString("N")[..10]);
        var res = await api.CreateAuthedClient(reg.Token).PostAsync("/api/rooms", null);
        var code = (await res.Content.ReadFromJsonAsync<CodeBody>())!.Code;
        var rooms = api.Services.GetRequiredService<RoomManager>();

        for (var i = 0; i < 40 && rooms.Get(code) is not null; i++)
        {
            api.Time.Advance(TimeSpan.FromSeconds(15));
            await Task.Delay(25);
        }

        Assert.Null(rooms.Get(code));
    }

    [Fact]
    public async Task CreateRoom_IsRateLimitedPerUser()
    {
        var reg = await api.RegisterAsync("r" + Guid.NewGuid().ToString("N")[..10]);
        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 21; i++) codes.Add((await api.CreateAuthedClient(reg.Token).PostAsync("/api/rooms", null)).StatusCode);

        Assert.All(codes.Take(20), c => Assert.Equal(HttpStatusCode.OK, c));
        Assert.Equal(HttpStatusCode.TooManyRequests, codes[20]);
    }
}
