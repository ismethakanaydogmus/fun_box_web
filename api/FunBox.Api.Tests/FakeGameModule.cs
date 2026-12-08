using System.Text.Json;
using FunBox.Api.Games;
using FunBox.Api.Rooms;

namespace FunBox.Api.Tests;

public class FakeGameModule : IGameModule
{
    public string Key => "fake";

    public IGameSession Start(Room room, JsonElement settings)
    {
        if (settings.ValueKind == JsonValueKind.Object && settings.TryGetProperty("fail", out _))
            throw new GameStartException("En az 4 oyuncu gerekli.");
        return new FakeSession();
    }

    public class FakeSession : IGameSession
    {
        public List<(Guid user, string action)> Actions { get; } = [];
        public bool IsFinished { get; set; }
        public object? ViewFor(Guid userId) => new Dictionary<string, object> { ["me"] = userId, ["actions"] = Actions.Count };

        public Task HandleAsync(Guid userId, string action, JsonElement payload)
        {
            Actions.Add((userId, action));
            if (action == "finish") IsFinished = true;
            return Task.CompletedTask;
        }

        public void OnPlayerConnectionChanged(Guid userId, bool connected) { }
    }
}
