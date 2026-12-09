using FunBox.Api.Data;
using FunBox.Api.Games.Tabu;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FunBox.Api.Tests;

[Collection("api")]
public class TabuCardSourceTests(ApiFactory api)
{
    private static string SeedPath => Path.Combine(AppContext.BaseDirectory, "Data", "taboo-cards.tr.json");

    private async Task<Guid> NewUser() => (await api.RegisterAsync("c" + Guid.NewGuid().ToString("N")[..10])).User.Id;

    private ITabuCardSource Source => api.Services.GetRequiredService<ITabuCardSource>();

    private async Task<T> Db<T>(Func<AppDbContext, Task<T>> work)
    {
        using var scope = api.Services.CreateScope();
        return await work(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    private Task<List<int>> AllIds() => Db(db => db.TabuCards.Select(c => c.Id).OrderBy(i => i).ToListAsync());

    private Task MarkSeen(Guid user, IEnumerable<(int card, DateTimeOffset at)> seen) => Db(async db =>
    {
        db.SeenCards.AddRange(seen.Select(s => new SeenCard { UserId = user, CardId = s.card, SeenAt = s.at }));
        return await db.SaveChangesAsync();
    });

    [Fact]
    public async Task Seed_IsIdempotent_AndUpdatesChangedCards()
    {
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var tx = await db.Database.BeginTransactionAsync();
        var count = await db.TabuCards.CountAsync();

        await TabuCardSeeder.SeedAsync(db, SeedPath);
        Assert.Equal(count, await db.TabuCards.CountAsync());

        var first = await db.TabuCards.AsNoTracking().OrderBy(c => c.Id).FirstAsync();
        var temp = Path.GetTempFileName();
        await File.WriteAllTextAsync(temp, $$"""
            [ { "category": "{{first.Category}}", "word": "{{first.Word}}", "forbidden": ["Bir", "İki", "Üç", "Dört", "Beş"] },
              { "category": "ev", "word": "Deneme kartı", "forbidden": ["A", "B", "C", "D", "E"] } ]
            """);
        await TabuCardSeeder.SeedAsync(db, temp);
        db.ChangeTracker.Clear();

        Assert.Equal(count + 1, await db.TabuCards.CountAsync());
        Assert.Equal(["Bir", "İki", "Üç", "Dört", "Beş"], (await db.TabuCards.SingleAsync(c => c.Id == first.Id)).Forbidden);
        await tx.RollbackAsync();
    }

    [Fact]
    public async Task Draw_PrefersCardsNoPlayerHasSeen()
    {
        var (u1, u2) = (await NewUser(), await NewUser());
        var ids = await AllIds();
        var unseen = ids.Take(3).ToHashSet();
        await MarkSeen(u1, ids.Skip(3).Select(id => (id, api.Time.GetUtcNow())));
        var used = new HashSet<int>();

        for (var i = 0; i < 3; i++)
        {
            var card = (await Source.DrawAsync([u1, u2], used))!;
            Assert.Contains(card.Id, unseen);
            used.Add(card.Id);
        }
    }

    [Fact]
    public async Task Draw_RecordsSeenForEveryPlayer()
    {
        var (u1, u2) = (await NewUser(), await NewUser());

        var card = (await Source.DrawAsync([u1, u2], new HashSet<int>()))!;

        var seenBy = await Db(db => db.SeenCards.Where(s => s.CardId == card.Id).Select(s => s.UserId).ToListAsync());
        Assert.Contains(u1, seenBy);
        Assert.Contains(u2, seenBy);
    }

    [Fact]
    public async Task Draw_WhenAllSeen_ReturnsOldestSeen()
    {
        var u = await NewUser();
        var ids = await AllIds();
        var now = api.Time.GetUtcNow();
        var oldest = ids[ids.Count / 2];
        await MarkSeen(u, ids.Select(id => (id, id == oldest ? now.AddDays(-30) : now.AddDays(-1))));

        var card = (await Source.DrawAsync([u], new HashSet<int>()))!;

        Assert.Equal(oldest, card.Id);
    }

    [Fact]
    public async Task Draw_NeverRepeatsInsideAGame()
    {
        var u = await NewUser();
        var total = (await AllIds()).Count;
        var used = new HashSet<int>();

        for (var i = 0; i < total; i++)
        {
            var card = (await Source.DrawAsync([u], used))!;
            Assert.True(used.Add(card.Id), $"card {card.Id} came twice");
            Assert.Equal(5, card.Forbidden.Length);
        }

        Assert.Null(await Source.DrawAsync([u], used));
    }
}
