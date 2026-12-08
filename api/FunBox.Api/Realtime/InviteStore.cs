using System.Collections.Concurrent;
using FunBox.Api.Common;

namespace FunBox.Api.Realtime;

public class InviteStore(TimeProvider time)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(2);

    private readonly ConcurrentDictionary<Guid, (Guid toId, InviteDto dto)> _invites = new();

    public InviteDto Create(UserDto from, Guid toId, string roomCode)
    {
        Prune();
        var dto = new InviteDto(Guid.NewGuid(), from, roomCode, time.GetUtcNow() + Lifetime);
        _invites[dto.Id] = (toId, dto);
        return dto;
    }

    /// <summary>Removes and returns the invite if it is addressed to this user and still valid.</summary>
    public InviteDto? Take(Guid inviteId, Guid userId)
    {
        if (!_invites.TryGetValue(inviteId, out var entry) || entry.toId != userId) return null;
        _invites.TryRemove(inviteId, out _);
        return entry.dto.ExpiresAt > time.GetUtcNow() ? entry.dto : null;
    }

    private void Prune()
    {
        var now = time.GetUtcNow();
        foreach (var (id, entry) in _invites)
            if (entry.dto.ExpiresAt <= now) _invites.TryRemove(id, out _);
    }
}
