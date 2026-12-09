using FunBox.Api.Rooms;

namespace FunBox.Api.Games.KimDahaMuhtemel;

public sealed class MuhtemelModule(IMuhtemelQuestionSource questions, TimeProvider time) : IGameModule
{
    public string Key => "kim-daha-muhtemel";

    public IGameSession Start(Room room) => new MuhtemelSession(
        () => room.HostId,
        () => room.Players.Select(p => new MuhtemelPlayer(p.User, p.Connected)).ToList(),
        questions,
        time,
        room.GameMemory.GetValueOrDefault(Key) as MuhtemelSettings,
        settings => room.GameMemory[Key] = settings);
}
