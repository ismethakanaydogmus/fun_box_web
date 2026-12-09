using System.Text.Json;

namespace FunBox.Api.Games.Tabu;

// Turns, clock, scoring and finish: filled in by Task 4.
public sealed partial class TabuSession
{
    public int Round { get; private set; }

    public void OnPlayerConnectionChanged(Guid userId, bool connected) { }

    private void StartGame()
    {
        Stage = "ready";
        Round = 1;
    }

    private Task<string?> HandleTurnAsync(Guid userId, string action, JsonElement payload) => Task.FromResult<string?>("Bilinmeyen işlem.");

    private TurnView? TurnViewFor(Guid userId) => null;
    private ReadyView? ReadyViewFor(Guid userId) => null;
    private FinishedView? FinishedViewFor(Guid userId) => null;
}
