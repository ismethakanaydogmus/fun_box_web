using FunBox.Api.Data;
using FunBox.Api.Games.KimDahaMuhtemel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FunBox.Api.Tests;

[Collection("api")]
public class MuhtemelQuestionSourceTests(ApiFactory api)
{
    private static string SeedPath => Path.Combine(AppContext.BaseDirectory, "Data", "kim-daha-muhtemel.tr.json");

    private async Task<Guid> NewUser() => (await api.RegisterAsync("q" + Guid.NewGuid().ToString("N")[..10])).User.Id;

    private IMuhtemelQuestionSource Source => api.Services.GetRequiredService<IMuhtemelQuestionSource>();

    private async Task<T> Db<T>(Func<AppDbContext, Task<T>> work)
    {
        using var scope = api.Services.CreateScope();
        return await work(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    private Task<List<int>> AllIds() => Db(db => db.MuhtemelQuestions.Select(q => q.Id).OrderBy(i => i).ToListAsync());

    private Task MarkSeen(Guid user, IEnumerable<(int question, DateTimeOffset at)> seen) => Db(async db =>
    {
        db.SeenQuestions.AddRange(seen.Select(s => new SeenQuestion { UserId = user, QuestionId = s.question, SeenAt = s.at }));
        return await db.SaveChangesAsync();
    });

    [Fact]
    public async Task Seed_IsIdempotent_UpdatesCategory_AndDropsRemovedQuestions()
    {
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var tx = await db.Database.BeginTransactionAsync();
        var count = await db.MuhtemelQuestions.CountAsync();
        Assert.True(count >= 1000, $"{count} soru");

        await MuhtemelQuestionSeeder.SeedAsync(db, SeedPath);
        Assert.Equal(count, await db.MuhtemelQuestions.CountAsync());

        var first = await db.MuhtemelQuestions.AsNoTracking().OrderBy(q => q.Id).FirstAsync();
        var temp = Path.GetTempFileName();
        await File.WriteAllTextAsync(temp, $$"""
            [ { "category": "eglence", "text": "{{first.Text}}" },
              { "category": "para", "text": "Kim deneme sorusuna cevap verir?" } ]
            """);
        await MuhtemelQuestionSeeder.SeedAsync(db, temp);
        db.ChangeTracker.Clear();

        Assert.Equal(2, await db.MuhtemelQuestions.CountAsync());
        Assert.Equal("eglence", (await db.MuhtemelQuestions.SingleAsync(q => q.Id == first.Id)).Category);
        Assert.True(await db.MuhtemelQuestions.AnyAsync(q => q.Text == "Kim deneme sorusuna cevap verir?"));
        await tx.RollbackAsync();
    }

    [Fact]
    public async Task Draw_PrefersQuestionsNoPlayerHasSeen()
    {
        var (u1, u2) = (await NewUser(), await NewUser());
        var ids = await AllIds();
        var unseen = ids.Take(3).ToHashSet();
        await MarkSeen(u1, ids.Skip(3).Select(id => (id, api.Time.GetUtcNow())));
        var used = new HashSet<int>();

        for (var i = 0; i < 3; i++)
        {
            var q = (await Source.DrawAsync([u1, u2], used))!;
            Assert.Contains(q.Id, unseen);
            used.Add(q.Id);
        }
    }

    [Fact]
    public async Task Draw_FallsBackToLeastAndOldestSeen()
    {
        var (u1, u2) = (await NewUser(), await NewUser());
        var ids = await AllIds();
        var now = api.Time.GetUtcNow();
        var (once, oldest) = (ids[10], ids[20]);
        // Everything seen by both, except "once" (seen by one player only, recently) and "oldest" (by both, long ago).
        await MarkSeen(u1, ids.Select(id => (id, id == oldest ? now.AddDays(-30) : now.AddDays(-1))));
        await MarkSeen(u2, ids.Where(id => id != once).Select(id => (id, id == oldest ? now.AddDays(-30) : now.AddDays(-1))));

        var first = (await Source.DrawAsync([u1, u2], new HashSet<int>()))!;
        var second = (await Source.DrawAsync([u1, u2], new HashSet<int> { first.Id }))!;

        Assert.Equal(once, first.Id);
        Assert.Equal(oldest, second.Id);
    }

    [Fact]
    public async Task Draw_NeverReturnsUsedInGame_NullWhenAllUsed()
    {
        var u = await NewUser();
        var ids = await AllIds();
        var used = ids.Skip(2).ToHashSet();

        var a = (await Source.DrawAsync([u], used))!;
        used.Add(a.Id);
        var b = (await Source.DrawAsync([u], used))!;
        used.Add(b.Id);

        Assert.Equal(ids.Take(2).Order(), new[] { a.Id, b.Id }.Order());
        Assert.StartsWith("Kim ", a.Text);
        Assert.Null(await Source.DrawAsync([u], used));
    }

    [Fact]
    public async Task Draw_RecordsSeenForEveryPlayer()
    {
        var (u1, u2) = (await NewUser(), await NewUser());

        var q = (await Source.DrawAsync([u1, u2], new HashSet<int>()))!;

        var seenBy = await Db(db => db.SeenQuestions.Where(s => s.QuestionId == q.Id).Select(s => s.UserId).ToListAsync());
        Assert.Contains(u1, seenBy);
        Assert.Contains(u2, seenBy);
    }
}
