using FunBox.Api.Games.Tabu;

namespace FunBox.Api.Tests;

/// <summary>Hands out cards 1..count in order, skipping ones used in the game; records who each card was drawn for.</summary>
public class FakeTabuCards(int count = 100) : ITabuCardSource
{
    public List<IReadOnlyCollection<Guid>> Calls { get; } = [];
    public bool Fail { get; set; }

    public static TabuCardDto Card(int id) => new(id, $"Kelime{id}", [$"Yasak{id}a", $"Yasak{id}b", $"Yasak{id}c", $"Yasak{id}d", $"Yasak{id}e"]);

    public Task<TabuCardDto?> DrawAsync(IReadOnlyCollection<Guid> players, IReadOnlySet<int> usedInGame)
    {
        if (Fail) throw new InvalidOperationException("db down");
        Calls.Add([.. players]);
        var id = Enumerable.Range(1, count).FirstOrDefault(i => !usedInGame.Contains(i));
        return Task.FromResult(id == 0 ? null : Card(id));
    }
}
