using FunBox.Api.Rooms;

namespace FunBox.Api.Games.CizGecir;

public sealed class CizGecirModule(TimeProvider time) : IGameModule
{
    public string Key => "ciz-gecir";

    public IGameSession Start(Room room) => new CizGecirSession(
        () => room.HostId,
        () => room.Players.Select(p => new CizPlayer(p.User, p.Connected)).ToList(),
        time,
        room.GameMemory.GetValueOrDefault(Key) as CizSettings,
        settings => room.GameMemory[Key] = settings);
}
