using System.Text.Json;
using FunBox.Api.Rooms;

namespace FunBox.Api.Games;

/// <summary>A game that can be played in a room (Tombala, Tabu, ...). Registered in DI as IGameModule.</summary>
public interface IGameModule
{
    string Key { get; }

    /// <summary>
    /// Starts a game. Everything game-specific (Tombala cards, Tabu teams, settings) happens inside the session,
    /// never in the room lobby. Throw <see cref="GameStartException"/> with a Turkish message if it can't start.
    /// </summary>
    IGameSession Start(Room room);
}

/// <summary>
/// A running game. All calls happen while holding <see cref="Room.Gate"/>.
/// Never call <c>RoomManager</c> or <c>RoomBroadcaster</c> from a session: both take the same gate and would deadlock.
/// The hub broadcasts after every call; timers that change state must go through the hub's path, not the session.
/// </summary>
public interface IGameSession
{
    /// <summary>What this user may see. Never include data the user must not see (e.g. hidden Tabu words).</summary>
    object? ViewFor(Guid userId);

    /// <returns>null on success, otherwise a Turkish message for the player (nothing is broadcast).</returns>
    Task<string?> HandleAsync(Guid userId, string action, JsonElement payload);

    bool IsFinished { get; }

    void OnPlayerConnectionChanged(Guid userId, bool connected);

    /// <summary>
    /// Called about once a second (under the room's gate) so timed games can move on their own, e.g. when a turn's time runs out.
    /// Return true if the state changed and must be broadcast.
    /// </summary>
    bool Tick() => false;

    /// <summary>
    /// A large piece of game data fetched apart from the room state (e.g. a drawing), so broadcasts stay small.
    /// The session decides who may have it: return null for an unknown id or one this user must not see.
    /// </summary>
    object? AssetFor(Guid userId, string id) => null;
}

public class GameStartException(string message) : Exception(message);
