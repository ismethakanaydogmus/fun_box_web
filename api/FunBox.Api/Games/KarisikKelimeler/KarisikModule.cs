using FunBox.Api.Rooms;

namespace FunBox.Api.Games.KarisikKelimeler;

public sealed class KarisikModule(IKarisikWordSource words, TimeProvider time) : IGameModule
{
    public string Key => "karisik-kelimeler";

    public IGameSession Start(Room room) => new KarisikSession(
        () => room.HostId,
        () => room.Players.Select(p => new KarisikPlayer(p.User, p.Connected)).ToList(),
        words,
        time,
        room.GameMemory.GetValueOrDefault(Key) as KarisikSettings,
        settings => room.GameMemory[Key] = settings);
}
