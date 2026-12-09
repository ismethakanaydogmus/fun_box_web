using FunBox.Api.Games.KimDahaMuhtemel;

namespace FunBox.Api.Tests;

/// <summary>Hands out questions 1..count in order, skipping ones used in the game.</summary>
public class FakeMuhtemelQuestions(int count = 100) : IMuhtemelQuestionSource
{
    public bool Fail { get; set; }

    public Task<MuhtemelQuestionDto?> DrawAsync(IReadOnlyCollection<Guid> players, IReadOnlySet<int> usedInGame)
    {
        if (Fail) throw new InvalidOperationException("db down");
        var id = Enumerable.Range(1, count).FirstOrDefault(i => !usedInGame.Contains(i));
        return Task.FromResult(id == 0 ? null : new MuhtemelQuestionDto(id, $"Kim soru {id}?"));
    }
}
