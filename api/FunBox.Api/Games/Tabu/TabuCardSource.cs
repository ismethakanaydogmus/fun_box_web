using System.Security.Cryptography;
using FunBox.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace FunBox.Api.Games.Tabu;

public sealed record TabuCardDto(int Id, string Word, string[] Forbidden);

public interface ITabuCardSource
{
    /// <summary>
    /// Picks a card none of <paramref name="players"/> has seen (else the least-seen, oldest-seen one), never one in
    /// <paramref name="usedInGame"/>, and records it as seen now for every player. Null when every card is used in this game.
    /// </summary>
    Task<TabuCardDto?> DrawAsync(IReadOnlyCollection<Guid> players, IReadOnlySet<int> usedInGame);
}

public sealed class EfTabuCardSource(IServiceScopeFactory scopes, TimeProvider time) : ITabuCardSource
{
    private int[]? _ids;

    public async Task<TabuCardDto?> DrawAsync(IReadOnlyCollection<Guid> players, IReadOnlySet<int> usedInGame)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        _ids ??= await db.TabuCards.Select(c => c.Id).ToArrayAsync();

        var candidates = _ids.Where(id => !usedInGame.Contains(id)).ToList();
        if (candidates.Count == 0) return null;

        var ids = players.ToArray();
        var seen = await db.SeenCards.Where(s => ids.Contains(s.UserId))
            .GroupBy(s => s.CardId)
            .Select(g => new { CardId = g.Key, Count = g.Count(), Last = g.Max(s => s.SeenAt) })
            .ToDictionaryAsync(s => s.CardId);

        var unseen = candidates.Where(id => !seen.ContainsKey(id)).ToList();
        var pick = unseen.Count > 0
            ? unseen[RandomNumberGenerator.GetInt32(unseen.Count)]
            : candidates.OrderBy(id => seen[id].Count).ThenBy(id => seen[id].Last).First();

        var now = time.GetUtcNow();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "SeenCards" ("UserId", "CardId", "SeenAt")
            SELECT u, {pick}, {now} FROM unnest({ids}) AS u
            ON CONFLICT ("UserId", "CardId") DO UPDATE SET "SeenAt" = excluded."SeenAt"
            """);

        var card = await db.TabuCards.AsNoTracking().SingleAsync(c => c.Id == pick);
        return new TabuCardDto(card.Id, card.Word, card.Forbidden);
    }
}
