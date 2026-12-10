using FunBox.Api.Rooms;

namespace FunBox.Api.Games.SonKart;

public sealed class SonKartModule(TimeProvider time) : IGameModule
{
    public string Key => "son-kart";

    public IGameSession Start(Room room) => new SonKartSession(
        () => room.HostId,
        () => room.Players.Select(p => new SonKartPlayer(p.User, p.Connected)).ToList(),
        time,
        room.GameMemory.GetValueOrDefault(Key) as SonKartSettings,
        settings => room.GameMemory[Key] = settings);
}
