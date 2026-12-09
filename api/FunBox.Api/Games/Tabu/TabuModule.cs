using FunBox.Api.Rooms;

namespace FunBox.Api.Games.Tabu;

public sealed class TabuModule(ITabuCardSource cards, TimeProvider time) : IGameModule
{
    public string Key => "tabu";

    public IGameSession Start(Room room) => new TabuSession(
        () => room.HostId,
        () => room.Players.Select(p => new TabuPlayer(p.User, p.Connected)).ToList(),
        cards,
        time,
        room.GameMemory.GetValueOrDefault(Key) as TabuMemory,
        memory => room.GameMemory[Key] = memory);
}
