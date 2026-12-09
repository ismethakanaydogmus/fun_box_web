using System.Text.Json;
using FunBox.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace FunBox.Api.Games.KimDahaMuhtemel;

/// <summary>One question as written in <c>Data/kim-daha-muhtemel.tr.json</c>.</summary>
public sealed record MuhtemelQuestionSeed(string Category, string Text);

public static class MuhtemelQuestionSeeder
{
    /// <summary>Adds new questions and updates changed categories, matched by text. Never deletes (seen records point at questions).</summary>
    public static async Task SeedAsync(AppDbContext db, string jsonPath)
    {
        var seeds = JsonSerializer.Deserialize<List<MuhtemelQuestionSeed>>(await File.ReadAllTextAsync(jsonPath), JsonSerializerOptions.Web)!;
        var existing = await db.MuhtemelQuestions.ToDictionaryAsync(q => q.Text);
        foreach (var s in seeds)
        {
            if (existing.TryGetValue(s.Text, out var question))
            {
                if (question.Category != s.Category) question.Category = s.Category;
            }
            else
            {
                var added = new MuhtemelQuestion { Text = s.Text, Category = s.Category };
                db.MuhtemelQuestions.Add(added);
                existing[s.Text] = added;
            }
        }
        await db.SaveChangesAsync();
    }
}
