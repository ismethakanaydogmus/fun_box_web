using FunBox.Api.Rooms;

namespace FunBox.Api.Games.Tombala;

public sealed class TombalaModule(TimeProvider time) : IGameModule
{
    public string Key => "tombala";

    public IGameSession Start(Room room) => new TombalaSession(
        () => room.HostId,
        id => room.Players.FirstOrDefault(p => p.User.Id == id)?.User,
        time);
}
