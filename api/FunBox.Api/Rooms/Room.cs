using FunBox.Api.Common;
using FunBox.Api.Games;

namespace FunBox.Api.Rooms;

public class RoomPlayer
{
    public required UserDto User { get; set; }
    public DateTimeOffset JoinedAt { get; init; }
    public bool Connected { get; set; }
    public DateTimeOffset? DisconnectedAt { get; set; }
}

public class Room(string code, Guid hostId)
{
    internal readonly List<RoomPlayer> PlayerList = [];

    public string Code { get; } = code;
    public IReadOnlyList<RoomPlayer> Players => PlayerList;
    public Guid HostId { get; internal set; } = hostId;
    public string? SelectedGame { get; internal set; }
    public IGameSession? Session { get; internal set; }
    public string Phase => Session is null ? "lobby" : Session.IsFinished ? "finished" : "playing";
    public DateTimeOffset? EmptySince { get; internal set; }

    /// <summary>What a game keeps between its rounds in this room (e.g. Tabu teams), by game key. Survives EndGame.</summary>
    public Dictionary<string, object> GameMemory { get; } = [];

    /// <summary>Serializes every change to this room and its game session.</summary>
    public SemaphoreSlim Gate { get; } = new(1, 1);

    /// <summary>Bumped for every broadcast snapshot, so clients can drop states that arrive out of order.</summary>
    public long Version { get; internal set; }

    public RoomView ViewFor(Guid userId) => new(
        Code,
        PlayerList.Select(p => new PlayerView(p.User, p.Connected, p.User.Id == HostId)).ToList(),
        SelectedGame,
        Phase,
        Session?.ViewFor(userId),
        Version);
}
