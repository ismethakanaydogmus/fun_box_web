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
        return new FakeSession(room);
    }

    public class FakeSession(Room room) : IGameSession
    {
        private bool _changed;
        private bool _throwOnTick;

        /// <summary>"tickme" makes the next Tick report a change once.</summary>
        public bool Tick()
        {
            if (_throwOnTick) throw new InvalidOperationException("tick failed");
            var c = _changed;
            _changed = false;
            return c;
        }

        public List<(Guid user, string action)> Actions { get; } = [];
        public bool IsFinished { get; set; }
        public object? ViewFor(Guid userId) => new Dictionary<string, object> { ["me"] = userId, ["actions"] = Actions.Count };

        public Task<string?> HandleAsync(Guid userId, string action, JsonElement payload)
        {
            if (action == "bad") return Task.FromResult<string?>("Olmaz.");
            Actions.Add((userId, action));
            if (action == "finish") IsFinished = true;
            if (action == "tickme") _changed = true;
            if (action == "tickthrow") _throwOnTick = true;
            if (action == "remember") room.GameMemory["fake"] = payload.GetProperty("value").GetString()!;
            return Task.FromResult<string?>(null);
        }

        public void OnPlayerConnectionChanged(Guid userId, bool connected) { }

        public object? AssetFor(Guid userId, string id) => id == "mine" ? new { owner = userId } : null;
    }
}
