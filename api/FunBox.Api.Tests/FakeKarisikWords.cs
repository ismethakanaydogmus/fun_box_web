using FunBox.Api.Games.KarisikKelimeler;

namespace FunBox.Api.Tests;

/// <summary>Hands out the given words: the first unused one of the asked band, else the first unused one.</summary>
public class FakeKarisikWords(params string[] words) : IKarisikWordSource
{
    public bool Fail { get; set; }
    public List<WordBand> Draws { get; } = [];

    public Task<KarisikWordDto?> DrawAsync(IReadOnlyCollection<Guid> players, IReadOnlySet<int> usedInGame, WordBand band)
    {
        if (Fail) throw new InvalidOperationException("db down");
        Draws.Add(band);
        var free = Enumerable.Range(1, words.Length).Where(id => !usedInGame.Contains(id)).ToList();
        var pick = free.Where(id => KarisikRules.BandOf(words[id - 1].Length) == band).Concat(free).FirstOrDefault();
        return Task.FromResult(pick == 0 ? null : new KarisikWordDto(pick, words[pick - 1]));
    }
}
