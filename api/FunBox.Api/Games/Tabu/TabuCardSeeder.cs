using System.Text.Json;
using FunBox.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace FunBox.Api.Games.Tabu;

/// <summary>One card as written in <c>Data/taboo-cards.tr.json</c>.</summary>
public sealed record TabuCardSeed(string Category, string Word, string[] Forbidden);

public static class TabuCardSeeder
{
    /// <summary>Adds new cards and updates changed ones, matched by word. Never deletes (seen records point at cards).</summary>
    public static async Task SeedAsync(AppDbContext db, string jsonPath)
    {
        var seeds = JsonSerializer.Deserialize<List<TabuCardSeed>>(await File.ReadAllTextAsync(jsonPath), JsonSerializerOptions.Web)!;
        var existing = await db.TabuCards.ToDictionaryAsync(c => c.Word);
        foreach (var s in seeds)
        {
            if (existing.TryGetValue(s.Word, out var card))
            {
                if (card.Category != s.Category) card.Category = s.Category;
                if (!card.Forbidden.SequenceEqual(s.Forbidden)) card.Forbidden = s.Forbidden;
            }
            else
            {
                var added = new TabuCard { Word = s.Word, Category = s.Category, Forbidden = s.Forbidden };
                db.TabuCards.Add(added);
                existing[s.Word] = added;
            }
        }
        await db.SaveChangesAsync();
    }
}
