using FunBox.Api.Rooms;

namespace FunBox.Api.Games.IsimSehir;

public sealed class IsimSehirModule(TimeProvider time) : IGameModule
{
    public string Key => "isim-sehir";

    public IGameSession Start(Room room) => new IsimSehirSession(
        () => room.HostId,
        () => room.Players.Select(p => new IsimSehirPlayer(p.User, p.Connected)).ToList(),
        time,
        room.GameMemory.GetValueOrDefault(Key) as IsimSehirSettings,
        settings => room.GameMemory[Key] = settings);
}
