using FunBox.Api.Common;
using FunBox.Api.Friends;
using FunBox.Api.Rooms;
using Microsoft.AspNetCore.SignalR;

namespace FunBox.Api.Realtime;

public class RoomBroadcaster(IHubContext<GameHub> hub)
{
    /// <summary>Sends every connected player their own view. Never call while holding the room's gate.</summary>
    public async Task BroadcastAsync(Room room)
    {
        List<(Guid id, RoomView view)> views;
        await room.Gate.WaitAsync();
        try
        {
            room.Version++;
            views = room.Players.Where(p => p.Connected).Select(p => (p.User.Id, room.ViewFor(p.User.Id))).ToList();
        }
        finally
        {
            room.Gate.Release();
        }

        await Task.WhenAll(views.Select(v => hub.Clients.User(v.id.ToString()).SendAsync("RoomState", v.view)));
    }
}

public class SignalRRoomEvents(RoomBroadcaster broadcaster, IHubContext<GameHub> hub) : IRoomEvents
{
    public async Task OnSweptAsync(SweepResult result)
    {
        foreach (var room in result.Changed) await broadcaster.BroadcastAsync(room);
        foreach (var closed in result.Closed)
            await hub.Clients.Users(closed.Members.Select(m => m.ToString())).SendAsync("RoomClosed", closed.Code);
    }
}

public class SignalRFriendNotifier(IHubContext<GameHub> hub) : IFriendNotifier
{
    public Task RequestReceived(Guid toUserId, FriendRequestDto dto) =>
        hub.Clients.User(toUserId.ToString()).SendAsync("FriendRequest", dto);

    public Task FriendsChanged(Guid userId) =>
        hub.Clients.User(userId.ToString()).SendAsync("FriendsChanged");
}

public class SubClaimUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) => connection.User.FindFirst("sub")?.Value;
}
