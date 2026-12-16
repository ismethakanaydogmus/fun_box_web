using FunBox.Api.Rooms;

namespace FunBox.Api.Games.BenKimim;

public sealed class BenKimimModule(TimeProvider time) : IGameModule
{
    public string Key => "ben-kimim";

    public IGameSession Start(Room room) => new BenKimimSession(
        () => room.HostId,
        () => room.Players.Select(p => new BkPlayer(p.User, p.Connected)).ToList(),
        time,
        room.GameMemory.GetValueOrDefault(Key) as BkSettings,
        settings => room.GameMemory[Key] = settings);
}
