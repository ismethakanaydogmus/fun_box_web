using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using FunBox.Api.Common;
using FunBox.Api.Games;

namespace FunBox.Api.Rooms;

public enum JoinResult { Ok, NotFound, Full }

public record ClosedRoom(string Code, List<Guid> Members);
public record SweepResult(List<Room> Changed, List<ClosedRoom> Closed);

/// <summary>
/// In-memory rooms. Every mutation of a room happens under its <see cref="Room.Gate"/>;
/// no method holds two rooms' gates at once.
/// </summary>
public class RoomManager(TimeProvider time, IEnumerable<IGameModule> modules, ILogger<RoomManager>? logger = null)
{
    private readonly ILogger log = logger ?? (ILogger)Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;
    public const int Capacity = 20;
    public static readonly TimeSpan SeatHold = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan EmptyRoomTtl = TimeSpan.FromMinutes(5);

    private readonly ConcurrentDictionary<string, Room> _rooms = new();
    private readonly ConcurrentDictionary<Guid, string> _userRoom = new();
    // One user's membership changes (create, join, leave) run one at a time, so a seat and _userRoom can't drift apart.
    private readonly ConcurrentDictionary<Guid, object> _userLocks = new();
    private readonly Dictionary<string, IGameModule> _modules = modules.ToDictionary(m => m.Key);

    public IEnumerable<string> GameKeys => _modules.Keys;

    public Room Create(UserDto host)
    {
        lock (UserLock(host.Id)) return CreateLocked(host);
    }

    private Room CreateLocked(UserDto host)
    {
        LeaveCurrent(host.Id);
        while (true)
        {
            var code = RandomNumberGenerator.GetInt32(10_000_000, 100_000_000).ToString();
            var room = new Room(code, host.Id) { EmptySince = time.GetUtcNow() };
            var now = time.GetUtcNow();
            room.PlayerList.Add(new RoomPlayer { User = host, JoinedAt = now, Connected = false, DisconnectedAt = now });
            if (!_rooms.TryAdd(code, room)) continue;
            _userRoom[host.Id] = code;
            return room;
        }
    }

    public Room? Get(string code) => _rooms.GetValueOrDefault(code);

    public string? RoomOf(Guid userId) => _userRoom.GetValueOrDefault(userId);

    /// <summary>Adds the user (or reconnects their seat) and marks them connected.</summary>
    public JoinResult Join(string code, UserDto user)
    {
        lock (UserLock(user.Id)) return JoinLocked(code, user);
    }

    private JoinResult JoinLocked(string code, UserDto user)
    {
        if (!_rooms.TryGetValue(code, out var room)) return JoinResult.NotFound;
        if (RoomOf(user.Id) is { } current && current != code) LeaveCurrent(user.Id);

        return Locked(room, () =>
        {
            if (!_rooms.ContainsKey(code)) return JoinResult.NotFound; // closed meanwhile
            var now = time.GetUtcNow();
            var seat = room.PlayerList.Find(p => p.User.Id == user.Id);
            if (seat is null)
            {
                if (room.PlayerList.Count >= Capacity) return JoinResult.Full;
                seat = new RoomPlayer { User = user, JoinedAt = now };
                room.PlayerList.Add(seat);
            }
            seat.User = user;
            seat.Connected = true;
            seat.DisconnectedAt = null;
            room.EmptySince = null;
            if (room.PlayerList.All(p => p.User.Id != room.HostId)) room.HostId = user.Id;
            _userRoom[user.Id] = code;
            room.Session?.OnPlayerConnectionChanged(user.Id, true);
            return JoinResult.Ok;
        });
    }

    public void SetConnected(string code, Guid userId, bool connected)
    {
        if (!_rooms.TryGetValue(code, out var room)) return;
        Locked(room, () =>
        {
            var seat = room.PlayerList.Find(p => p.User.Id == userId);
            if (seat is null || seat.Connected == connected) return 0;
            seat.Connected = connected;
            seat.DisconnectedAt = connected ? null : time.GetUtcNow();
            room.Session?.OnPlayerConnectionChanged(userId, connected);
            UpdateEmpty(room);
            return 0;
        });
    }

    public void Leave(string code, Guid userId)
    {
        lock (UserLock(userId)) LeaveLocked(code, userId);
    }

    private void LeaveLocked(string code, Guid userId)
    {
        if (!_rooms.TryGetValue(code, out var room)) return;
        Locked(room, () =>
        {
            Remove(room, userId);
            return 0;
        });
    }

    private object UserLock(Guid userId) => _userLocks.GetOrAdd(userId, _ => new object());

    public bool SelectGame(string code, Guid byUserId, string? gameKey)
    {
        if (gameKey is null || !_rooms.TryGetValue(code, out var room)) return false;
        return Locked(room, () =>
        {
            if (room.HostId != byUserId || room.Session is not null || !_modules.ContainsKey(gameKey)) return false;
            room.SelectedGame = gameKey;
            return true;
        });
    }

    /// <summary>Returns null on success, otherwise a Turkish message for the host.</summary>
    public string? StartGame(string code, Guid byUserId)
    {
        if (!_rooms.TryGetValue(code, out var room)) return "Oda bulunamadı.";
        return Locked(room, () =>
        {
            if (room.HostId != byUserId) return "Oyunu yalnızca oda sahibi başlatabilir.";
            if (room.Session is not null) return "Oyun zaten sürüyor.";
            if (room.SelectedGame is null || !_modules.TryGetValue(room.SelectedGame, out var module)) return "Önce bir oyun seç.";
            try
            {
                room.Session = module.Start(room);
                return null;
            }
            catch (GameStartException e)
            {
                return e.Message;
            }
        });
    }

    /// <summary>Host only: stops the game (running or finished) and returns everyone to the lobby.</summary>
    public string? EndGame(string code, Guid byUserId)
    {
        if (!_rooms.TryGetValue(code, out var room)) return "Oda bulunamadı.";
        return Locked(room, () =>
        {
            if (room.HostId != byUserId) return "Oyunu yalnızca oda sahibi bitirebilir.";
            if (room.Session is null) return "Oyun yok.";
            room.Session = null;
            return (string?)null;
        });
    }

    /// <summary>Lets every running game move on with time; returns the rooms whose game changed and must be broadcast.
    /// A room that is busy (e.g. a turn action waiting on the database) is skipped and ticked next time;
    /// a game whose tick throws is logged and doesn't stop the others.
    /// </summary>
    public List<Room> TickGames()
    {
        var changed = new List<Room>();
        foreach (var room in _rooms.Values)
        {
            try
            {
                if (TryLocked(room, () => room.Session is { IsFinished: false } s && s.Tick())) changed.Add(room);
            }
            catch (Exception e)
            {
                log.LogError(e, "Oda {Code} oyun saati başarısız oldu.", room.Code);
            }
        }
        return changed;
    }

    /// <summary>Drops seats held longer than <see cref="SeatHold"/> and closes rooms empty for <see cref="EmptyRoomTtl"/>.</summary>
    public SweepResult Sweep()
    {
        var now = time.GetUtcNow();
        var result = new SweepResult([], []);
        foreach (var room in _rooms.Values)
        {
            try { SweepRoom(room, now, result); }
            catch (Exception e) { log.LogError(e, "Oda {Code} temizlenemedi.", room.Code); }
        }
        return result;
    }

    /// <summary>A busy room is left for the next sweep.</summary>
    private void SweepRoom(Room room, DateTimeOffset now, SweepResult result) =>
        TryLocked(room, () =>
        {
            var expired = room.PlayerList.Where(p => !p.Connected && now - p.DisconnectedAt >= SeatHold).ToList();
            foreach (var p in expired) Remove(room, p.User.Id);

            if (room.EmptySince is { } since && now - since >= EmptyRoomTtl)
            {
                _rooms.TryRemove(room.Code, out _);
                var members = room.PlayerList.Select(p => p.User.Id).ToList();
                foreach (var id in members) _userRoom.TryRemove(KeyValuePair.Create(id, room.Code));
                room.PlayerList.Clear();
                room.Session = null;
                result.Closed.Add(new ClosedRoom(room.Code, members));
            }
            else if (expired.Count > 0)
            {
                result.Changed.Add(room);
            }
            return 0;
        });

    /// <summary>Caller holds the user's lock.</summary>
    private void LeaveCurrent(Guid userId)
    {
        if (RoomOf(userId) is { } code) LeaveLocked(code, userId);
    }

    /// <summary>Caller holds the room's gate.</summary>
    private void Remove(Room room, Guid userId)
    {
        if (room.PlayerList.RemoveAll(p => p.User.Id == userId) == 0) return;
        _userRoom.TryRemove(KeyValuePair.Create(userId, room.Code));
        room.Session?.OnPlayerConnectionChanged(userId, false);
        if (room.HostId == userId)
        {
            var next = room.PlayerList.Where(p => p.Connected).MinBy(p => p.JoinedAt)
                       ?? room.PlayerList.MinBy(p => p.JoinedAt);
            if (next is not null) room.HostId = next.User.Id;
        }
        UpdateEmpty(room);
    }

    private void UpdateEmpty(Room room)
    {
        if (room.PlayerList.Any(p => p.Connected)) room.EmptySince = null;
        else room.EmptySince ??= time.GetUtcNow();
    }

    /// <summary>Runs <paramref name="action"/> only if the room's gate is free right now; otherwise returns default.</summary>
    private static T? TryLocked<T>(Room room, Func<T> action)
    {
        if (!room.Gate.Wait(0)) return default;
        try { return action(); }
        finally { room.Gate.Release(); }
    }

    private static T Locked<T>(Room room, Func<T> action)
    {
        room.Gate.Wait();
        try { return action(); }
        finally { room.Gate.Release(); }
    }
}
