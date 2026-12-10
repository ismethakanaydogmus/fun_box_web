using System.Security.Cryptography;
using FunBox.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace FunBox.Api.Games.KarisikKelimeler;

public sealed record KarisikWordDto(int Id, string Text);

public interface IKarisikWordSource
{
    /// <summary>
    /// Picks a word of <paramref name="band"/> none of <paramref name="players"/> has seen (else the least-seen, oldest-seen one),
    /// never one in <paramref name="usedInGame"/>, and records it as seen now for every player. When the band has no word left
    /// for this game it looks in the other bands; null when every word is used in this game.
    /// </summary>
    Task<KarisikWordDto?> DrawAsync(IReadOnlyCollection<Guid> players, IReadOnlySet<int> usedInGame, WordBand band);
}

public sealed class EfKarisikWordSource(IServiceScopeFactory scopes, TimeProvider time) : IKarisikWordSource
{
    private (int Id, WordBand Band)[]? _words;

    public async Task<KarisikWordDto?> DrawAsync(IReadOnlyCollection<Guid> players, IReadOnlySet<int> usedInGame, WordBand band)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        _words ??= (await db.KarisikWords.Select(w => new { w.Id, w.Text }).ToListAsync())
            .Select(w => (w.Id, KarisikRules.BandOf(w.Text.Length))).ToArray();

        var free = _words.Where(w => !usedInGame.Contains(w.Id)).ToList();
        var candidates = free.Where(w => w.Band == band).Select(w => w.Id).ToList();
        foreach (var other in Enum.GetValues<WordBand>())
            if (candidates.Count == 0) candidates = free.Where(w => w.Band == other).Select(w => w.Id).ToList();
        if (candidates.Count == 0) return null;

        var ids = players.ToArray();
        var seen = await db.SeenWords.Where(s => ids.Contains(s.UserId))
            .GroupBy(s => s.WordId)
            .Select(g => new { WordId = g.Key, Count = g.Count(), Last = g.Max(s => s.SeenAt) })
            .ToDictionaryAsync(s => s.WordId);

        var unseen = candidates.Where(id => !seen.ContainsKey(id)).ToList();
        var pick = unseen.Count > 0
            ? unseen[RandomNumberGenerator.GetInt32(unseen.Count)]
            : candidates.OrderBy(id => seen[id].Count).ThenBy(id => seen[id].Last).First();

        var now = time.GetUtcNow();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "SeenWords" ("UserId", "WordId", "SeenAt")
            SELECT u, {pick}, {now} FROM unnest({ids}) AS u
            ON CONFLICT ("UserId", "WordId") DO UPDATE SET "SeenAt" = excluded."SeenAt"
            """);

        var word = await db.KarisikWords.AsNoTracking().SingleAsync(w => w.Id == pick);
        return new KarisikWordDto(word.Id, word.Text);
    }
}
