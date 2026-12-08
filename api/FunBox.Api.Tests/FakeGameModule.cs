using System.Text.Json;
using FunBox.Api.Games;
using FunBox.Api.Rooms;

namespace FunBox.Api.Tests;

public class FakeGameModule : IGameModule
{
    public string Key => "fake";

    public IGameSession Start(Room room)
    {
        if (room.Players.Count < 2) throw new GameStartException("En az 2 oyuncu gerekli.");
        return new FakeSession();
    }

    public class FakeSession : IGameSession
    {
        public List<(Guid user, string action)> Actions { get; } = [];
        public bool IsFinished { get; set; }
        public object? ViewFor(Guid userId) => new Dictionary<string, object> { ["me"] = userId, ["actions"] = Actions.Count };

        public Task<string?> HandleAsync(Guid userId, string action, JsonElement payload)
        {
            if (action == "bad") return Task.FromResult<string?>("Olmaz.");
            Actions.Add((userId, action));
            if (action == "finish") IsFinished = true;
            return Task.FromResult<string?>(null);
        }

        public void OnPlayerConnectionChanged(Guid userId, bool connected) { }
    }
}
