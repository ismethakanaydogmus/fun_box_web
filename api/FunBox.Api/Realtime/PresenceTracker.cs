using System.Collections.Concurrent;
using FunBox.Api.Friends;
using FunBox.Api.Rooms;
using Microsoft.AspNetCore.SignalR;

namespace FunBox.Api.Realtime;

/// <summary>One live connection per user. A newer connection replaces the older one.</summary>
public class PresenceTracker(RoomManager rooms) : IPresenceReader
{
    private readonly ConcurrentDictionary<Guid, HubCallerContext> _current = new();

    /// <summary>Registers the connection and returns the one it replaced, if any.</summary>
    public HubCallerContext? Register(Guid userId, HubCallerContext ctx)
    {
        HubCallerContext? old = null;
        _current.AddOrUpdate(userId, ctx, (_, prev) => { old = prev; return ctx; });
        return old?.ConnectionId == ctx.ConnectionId ? null : old;
    }

    /// <summary>True if this connection was the user's current one (and is now removed).</summary>
    public bool Unregister(Guid userId, string connectionId) =>
        _current.TryGetValue(userId, out var ctx) && ctx.ConnectionId == connectionId &&
        _current.TryRemove(KeyValuePair.Create(userId, ctx));

    public bool IsOnline(Guid userId) => _current.ContainsKey(userId);

    public string StatusOf(Guid userId)
    {
        if (!IsOnline(userId)) return "offline";
        if (rooms.RoomOf(userId) is { } code &&
            rooms.Get(code)?.Players.FirstOrDefault(p => p.User.Id == userId) is { Connected: true })
            return "inRoom";
        return "online";
    }
}
