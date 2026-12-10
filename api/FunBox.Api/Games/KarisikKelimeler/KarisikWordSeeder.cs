using System.Text.Json;
using FunBox.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace FunBox.Api.Games.KarisikKelimeler;

public static class KarisikWordSeeder
{
    /// <summary>
    /// Makes the table match <c>Data/karisik-kelimeler.tr.json</c>: adds new words and removes words the file no longer has
    /// (their seen records go with them). An empty file removes nothing.
    /// </summary>
    public static async Task SeedAsync(AppDbContext db, string jsonPath)
    {
        var words = JsonSerializer.Deserialize<List<string>>(await File.ReadAllTextAsync(jsonPath))!;
        var existing = await db.KarisikWords.ToDictionaryAsync(w => w.Text);
        foreach (var text in words.Where(t => !existing.ContainsKey(t)).Distinct())
            db.KarisikWords.Add(new KarisikWord { Text = text });
        if (words.Count > 0)
        {
            var keep = words.ToHashSet();
            db.KarisikWords.RemoveRange(existing.Values.Where(w => !keep.Contains(w.Text)));
        }
        await db.SaveChangesAsync();
    }
}
