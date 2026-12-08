using FunBox.Api.Common;
using FunBox.Api.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FunBox.Api.Friends;

public enum FriendRequestResult { Sent, BecameFriends, AlreadyFriends, AlreadyPending, Self }

/// <summary>Pushes friend events to online users (SignalR in production).</summary>
public interface IFriendNotifier
{
    Task RequestReceived(Guid toUserId, FriendRequestDto dto);
    Task FriendsChanged(Guid userId);
}

public class NullFriendNotifier : IFriendNotifier
{
    public Task RequestReceived(Guid toUserId, FriendRequestDto dto) => Task.CompletedTask;
    public Task FriendsChanged(Guid userId) => Task.CompletedTask;
}

/// <summary>"offline" | "online" | "inRoom".</summary>
public interface IPresenceReader
{
    string StatusOf(Guid userId);
}

public class OfflinePresenceReader : IPresenceReader
{
    public string StatusOf(Guid userId) => "offline";
}

public class FriendService(AppDbContext db, IFriendNotifier notifier, TimeProvider time)
{
    public async Task<bool> AreFriendsAsync(Guid x, Guid y)
    {
        var (a, b) = Friendship.Order(x, y);
        return await db.Friendships.AnyAsync(f => f.UserAId == a && f.UserBId == b);
    }

    public async Task<List<Guid>> FriendIdsAsync(Guid userId) =>
        await db.Friendships
            .Where(f => f.UserAId == userId || f.UserBId == userId)
            .Select(f => f.UserAId == userId ? f.UserBId : f.UserAId)
            .ToListAsync();

    public async Task<FriendRequestResult> SendAsync(Guid fromId, Guid toId)
    {
        if (fromId == toId) return FriendRequestResult.Self;
        if (await AreFriendsAsync(fromId, toId)) return FriendRequestResult.AlreadyFriends;
        if (await db.FriendRequests.AnyAsync(r => r.FromId == fromId && r.ToId == toId)) return FriendRequestResult.AlreadyPending;

        var reverse = await db.FriendRequests.FirstOrDefaultAsync(r => r.FromId == toId && r.ToId == fromId);
        if (reverse is not null)
        {
            db.FriendRequests.Remove(reverse);
            return await BefriendAsync(fromId, toId) ? FriendRequestResult.BecameFriends : FriendRequestResult.AlreadyFriends;
        }

        var req = new FriendRequest { Id = Guid.NewGuid(), FromId = fromId, ToId = toId, CreatedAt = time.GetUtcNow() };
        db.FriendRequests.Add(req);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return FriendRequestResult.AlreadyPending;
        }

        var dto = await RequestDtos(db.FriendRequests.Where(r => r.Id == req.Id)).SingleAsync();
        await notifier.RequestReceived(toId, dto);
        return FriendRequestResult.Sent;
    }

    public async Task<bool> AcceptAsync(Guid userId, Guid requestId)
    {
        var req = await db.FriendRequests.FirstOrDefaultAsync(r => r.Id == requestId && r.ToId == userId);
        if (req is null) return false;
        db.FriendRequests.Remove(req);
        await BefriendAsync(req.FromId, req.ToId);
        return true;
    }

    public async Task<bool> DeclineAsync(Guid userId, Guid requestId)
    {
        var deleted = await db.FriendRequests.Where(r => r.Id == requestId && r.ToId == userId).ExecuteDeleteAsync();
        return deleted > 0;
    }

    public async Task<bool> RemoveAsync(Guid userId, Guid friendId)
    {
        var (a, b) = Friendship.Order(userId, friendId);
        var deleted = await db.Friendships.Where(f => f.UserAId == a && f.UserBId == b).ExecuteDeleteAsync();
        if (deleted == 0) return false;
        await notifier.FriendsChanged(userId);
        await notifier.FriendsChanged(friendId);
        return true;
    }

    public async Task<FriendsResponse> ListAsync(Guid userId, IPresenceReader presence)
    {
        var friends = await db.Friendships
            .Where(f => f.UserAId == userId || f.UserBId == userId)
            .Select(f => f.UserAId == userId ? f.UserB : f.UserA)
            .OrderBy(u => u.UsernameNormalized)
            .ToListAsync();
        var incoming = await RequestDtos(db.FriendRequests.Where(r => r.ToId == userId)).ToListAsync();
        var outgoing = await RequestDtos(db.FriendRequests.Where(r => r.FromId == userId)).ToListAsync();
        return new FriendsResponse(
            friends.Select(u => new FriendDto(u.ToDto(), presence.StatusOf(u.Id))).ToList(),
            incoming, outgoing);
    }

    /// <summary>Saves pending changes plus the friendship; false if it already existed.</summary>
    private async Task<bool> BefriendAsync(Guid x, Guid y)
    {
        var (a, b) = Friendship.Order(x, y);
        db.Friendships.Add(new Friendship { UserAId = a, UserBId = b, CreatedAt = time.GetUtcNow() });
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            return false;
        }
        await notifier.FriendsChanged(x);
        await notifier.FriendsChanged(y);
        return true;
    }

    private static IQueryable<FriendRequestDto> RequestDtos(IQueryable<FriendRequest> q) =>
        q.OrderByDescending(r => r.CreatedAt).Select(r => new FriendRequestDto(
            r.Id,
            new UserDto(r.From.Id, r.From.Username, r.From.Tag, new AvatarDto(r.From.AvatarKind ?? "none", r.From.AvatarValue)),
            new UserDto(r.To.Id, r.To.Username, r.To.Tag, new AvatarDto(r.To.AvatarKind ?? "none", r.To.AvatarValue)),
            r.CreatedAt));
}
