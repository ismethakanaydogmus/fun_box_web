using System.Text.Json;
using FunBox.Api.Rooms;

namespace FunBox.Api.Games;

/// <summary>A game that can be played in a room (Tombala, Tabu, ...). Registered in DI as IGameModule.</summary>
public interface IGameModule
{
    string Key { get; }

    /// <summary>Starts a game. Throw <see cref="GameStartException"/> with a Turkish message if it can't start.</summary>
    IGameSession Start(Room room, JsonElement settings);
}

/// <summary>A running game. All calls happen while holding <see cref="Room.Gate"/>.</summary>
public interface IGameSession
{
    /// <summary>What this user may see. Never include data the user must not see (e.g. hidden Tabu words).</summary>
    object? ViewFor(Guid userId);

    Task HandleAsync(Guid userId, string action, JsonElement payload);

    bool IsFinished { get; }

    void OnPlayerConnectionChanged(Guid userId, bool connected);
}

public class GameStartException(string message) : Exception(message);
