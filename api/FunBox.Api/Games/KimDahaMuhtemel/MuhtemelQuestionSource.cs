using System.Security.Cryptography;
using FunBox.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace FunBox.Api.Games.KimDahaMuhtemel;

public sealed record MuhtemelQuestionDto(int Id, string Text);

public interface IMuhtemelQuestionSource
{
    /// <summary>
    /// Picks a question none of <paramref name="players"/> has seen (else the least-seen, oldest-seen one), never one in
    /// <paramref name="usedInGame"/>, and records it as seen now for every player. Null when every question is used in this game.
    /// </summary>
    Task<MuhtemelQuestionDto?> DrawAsync(IReadOnlyCollection<Guid> players, IReadOnlySet<int> usedInGame);
}

public sealed class EfMuhtemelQuestionSource(IServiceScopeFactory scopes, TimeProvider time) : IMuhtemelQuestionSource
{
    private int[]? _ids;

    public async Task<MuhtemelQuestionDto?> DrawAsync(IReadOnlyCollection<Guid> players, IReadOnlySet<int> usedInGame)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        _ids ??= await db.MuhtemelQuestions.Select(q => q.Id).ToArrayAsync();

        var candidates = _ids.Where(id => !usedInGame.Contains(id)).ToList();
        if (candidates.Count == 0) return null;

        var ids = players.ToArray();
        var seen = await db.SeenQuestions.Where(s => ids.Contains(s.UserId))
            .GroupBy(s => s.QuestionId)
            .Select(g => new { QuestionId = g.Key, Count = g.Count(), Last = g.Max(s => s.SeenAt) })
            .ToDictionaryAsync(s => s.QuestionId);

        var unseen = candidates.Where(id => !seen.ContainsKey(id)).ToList();
        var pick = unseen.Count > 0
            ? unseen[RandomNumberGenerator.GetInt32(unseen.Count)]
            : candidates.OrderBy(id => seen[id].Count).ThenBy(id => seen[id].Last).First();

        var now = time.GetUtcNow();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "SeenQuestions" ("UserId", "QuestionId", "SeenAt")
            SELECT u, {pick}, {now} FROM unnest({ids}) AS u
            ON CONFLICT ("UserId", "QuestionId") DO UPDATE SET "SeenAt" = excluded."SeenAt"
            """);

        var question = await db.MuhtemelQuestions.AsNoTracking().SingleAsync(q => q.Id == pick);
        return new MuhtemelQuestionDto(question.Id, question.Text);
    }
}
