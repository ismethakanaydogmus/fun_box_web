using System.Text.Json;
using FunBox.Api.Auth;
using FunBox.Api.Data;
using FunBox.Api.Friends;
using FunBox.Api.Rooms;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace FunBox.Api.Realtime;

[Authorize]
public class GameHub(
    RoomManager rooms,
    PresenceTracker presence,
    RoomBroadcaster broadcaster,
    InviteStore invites,
    FriendService friends,
    JoinAttempts joinAttempts,
    AppDbContext db) : Hub
{
    private Guid Me => Context.User!.UserId();

    public override async Task OnConnectedAsync()
    {
        var replaced = presence.Register(Me, Context);
        if (replaced is not null)
        {
            await Clients.Client(replaced.ConnectionId).SendAsync("Replaced");
            replaced.Abort();
        }
        await NotifyFriendsAsync(Me);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (!presence.Unregister(Me, Context.ConnectionId)) return; // replaced by a newer connection
        if (rooms.RoomOf(Me) is { } code && rooms.Get(code) is { } room)
        {
            rooms.SetConnected(code, Me, false);
            await broadcaster.BroadcastAsync(room);
        }
        await NotifyFriendsAsync(Me);
    }

    /// <returns>"ok" | "notFound" | "full" | "tooMany"</returns>
    public async Task<string> JoinRoom(string? code)
    {
        if (!joinAttempts.TryTake(Me)) return "tooMany";
        if (code is not { Length: 8 } || !code.All(char.IsAsciiDigit)) return "notFound";
        var user = await db.Users.FindAsync(Me);
        if (user is null) return "notFound";

        var previous = rooms.RoomOf(Me);
        var result = rooms.Join(code, user.ToDto());
        if (result != JoinResult.Ok) return result == JoinResult.Full ? "full" : "notFound";

        if (previous is not null && previous != code && rooms.Get(previous) is { } old) await broadcaster.BroadcastAsync(old);
        await broadcaster.BroadcastAsync(rooms.Get(code)!);
        await NotifyFriendsAsync(Me);
        return "ok";
    }

    public async Task LeaveRoom()
    {
        if (rooms.RoomOf(Me) is not { } code) return;
        rooms.Leave(code, Me);
        if (rooms.Get(code) is { } room) await broadcaster.BroadcastAsync(room);
        await NotifyFriendsAsync(Me);
    }

    public async Task<bool> SelectGame(string? key)
    {
        if (CurrentRoom() is not { } room || !rooms.SelectGame(room.Code, Me, key)) return false;
        await broadcaster.BroadcastAsync(room);
        return true;
    }

    /// <returns>"ok" or a Turkish error message.</returns>
    public async Task<string> StartGame()
    {
        if (CurrentRoom() is not { } room) return "Oda bulunamadı.";
        var error = rooms.StartGame(room.Code, Me);
        if (error is not null) return error;
        await broadcaster.BroadcastAsync(room);
        return "ok";
    }

    /// <returns>"ok" or a Turkish error message (errors are not broadcast).</returns>
    public async Task<string> GameAction(string action, JsonElement payload)
    {
        if (CurrentRoom() is not { } room) return "Oyun yok.";
        string? error;
        await room.Gate.WaitAsync();
        try
        {
            if (room.Session is null || room.Players.All(p => p.User.Id != Me)) return "Oyun yok.";
            error = await room.Session.HandleAsync(Me, action, payload);
        }
        finally
        {
            room.Gate.Release();
        }
        if (error is not null) return error;
        await broadcaster.BroadcastAsync(room);
        return "ok";
    }

    /// <returns>The game's asset with this id, or null if there is none or this user may not have it.</returns>
    public async Task<object?> GameAsset(string? id)
    {
        if (id is null || id.Length > 64 || CurrentRoom() is not { } room) return null;
        await room.Gate.WaitAsync();
        try
        {
            if (room.Session is null || room.Players.All(p => p.User.Id != Me)) return null;
            return room.Session.AssetFor(Me, id);
        }
        finally
        {
            room.Gate.Release();
        }
    }

    /// <returns>"ok" or a Turkish error message.</returns>
    public async Task<string> EndGame()
    {
        if (CurrentRoom() is not { } room) return "Oda bulunamadı.";
        var error = rooms.EndGame(room.Code, Me);
        if (error is not null) return error;
        await broadcaster.BroadcastAsync(room);
        return "ok";
    }

    /// <returns>"ok" | "notInRoom" | "notFriend" | "offline"</returns>
    public async Task<string> Invite(Guid friendId)
    {
        if (CurrentRoom() is not { } room) return "notInRoom";
        if (!await friends.AreFriendsAsync(Me, friendId)) return "notFriend";
        if (!presence.IsOnline(friendId)) return "offline";

        var me = await db.Users.FindAsync(Me);
        var invite = invites.Create(me!.ToDto(), friendId, room.Code);
        await Clients.User(friendId.ToString()).SendAsync("Invited", invite);
        return "ok";
    }

    /// <returns>The room code to join when accepted, "declined", or "expired".</returns>
    public string RespondInvite(Guid inviteId, bool accept)
    {
        var invite = invites.Take(inviteId, Me);
        if (invite is null || rooms.Get(invite.RoomCode) is null) return "expired";
        return accept ? invite.RoomCode : "declined";
    }

    private Room? CurrentRoom() => rooms.RoomOf(Me) is { } code ? rooms.Get(code) : null;

    private async Task NotifyFriendsAsync(Guid userId)
    {
        var ids = await friends.FriendIdsAsync(userId);
        if (ids.Count == 0) return;
        await Clients.Users(ids.Select(i => i.ToString())).SendAsync("FriendStatus", userId, presence.StatusOf(userId));
    }
}
