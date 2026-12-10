using FunBox.Api.Data;
using FunBox.Api.Games.KarisikKelimeler;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FunBox.Api.Tests;

[Collection("api")]
public class KarisikWordSourceTests(ApiFactory api)
{
    private static string SeedPath => Path.Combine(AppContext.BaseDirectory, "Data", "karisik-kelimeler.tr.json");

    private async Task<Guid> NewUser() => (await api.RegisterAsync("k" + Guid.NewGuid().ToString("N")[..10])).User.Id;

    private IKarisikWordSource Source => api.Services.GetRequiredService<IKarisikWordSource>();

    private async Task<T> Db<T>(Func<AppDbContext, Task<T>> work)
    {
        using var scope = api.Services.CreateScope();
        return await work(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    private Task<List<KarisikWord>> All() => Db(db => db.KarisikWords.AsNoTracking().OrderBy(w => w.Id).ToListAsync());

    private async Task<List<int>> Ids(WordBand band) =>
        (await All()).Where(w => KarisikRules.BandOf(w.Text.Length) == band).Select(w => w.Id).ToList();

    private Task MarkSeen(Guid user, IEnumerable<(int word, DateTimeOffset at)> seen) => Db(async db =>
    {
        db.SeenWords.AddRange(seen.Select(s => new SeenWord { UserId = user, WordId = s.word, SeenAt = s.at }));
        return await db.SaveChangesAsync();
    });

    [Fact]
    public async Task Seed_LoadsThePool_IsIdempotent_AndDropsRemovedWords()
    {
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var tx = await db.Database.BeginTransactionAsync();
        var count = await db.KarisikWords.CountAsync();
        Assert.True(count >= 2200, $"{count} kelime");

        await KarisikWordSeeder.SeedAsync(db, SeedPath);
        Assert.Equal(count, await db.KarisikWords.CountAsync());

        var temp = Path.GetTempFileName();
        await File.WriteAllTextAsync(temp, """["kalem", "denemelik"]""");
        await KarisikWordSeeder.SeedAsync(db, temp);
        db.ChangeTracker.Clear();

        Assert.Equal(["denemelik", "kalem"], await db.KarisikWords.Select(w => w.Text).OrderBy(t => t).ToListAsync());
        await tx.RollbackAsync();
    }

    [Theory]
    [InlineData(WordBand.Short)]
    [InlineData(WordBand.Medium)]
    [InlineData(WordBand.Long)]
    public async Task Draw_ReturnsAWordOfTheAskedBand(WordBand band)
    {
        var w = (await Source.DrawAsync([await NewUser()], new HashSet<int>(), band))!;
        Assert.Equal(band, KarisikRules.BandOf(w.Text.Length));
    }

    [Fact]
    public async Task Draw_PrefersWordsNoPlayerHasSeen()
    {
        var (u1, u2) = (await NewUser(), await NewUser());
        var ids = await Ids(WordBand.Short);
        var unseen = ids.Take(3).ToHashSet();
        await MarkSeen(u1, ids.Skip(3).Select(id => (id, api.Time.GetUtcNow())));
        var used = new HashSet<int>();

        for (var i = 0; i < 3; i++)
        {
            var w = (await Source.DrawAsync([u1, u2], used, WordBand.Short))!;
            Assert.Contains(w.Id, unseen);
            used.Add(w.Id);
        }
    }

    [Fact]
    public async Task Draw_WhenAllSeen_PicksLeastThenOldestSeen()
    {
        var (u1, u2) = (await NewUser(), await NewUser());
        var ids = await Ids(WordBand.Long);
        var now = api.Time.GetUtcNow();
        var (once, oldest) = (ids[10], ids[20]);
        await MarkSeen(u1, ids.Select(id => (id, id == oldest ? now.AddDays(-30) : now.AddDays(-1))));
        await MarkSeen(u2, ids.Where(id => id != once).Select(id => (id, id == oldest ? now.AddDays(-30) : now.AddDays(-1))));

        var first = (await Source.DrawAsync([u1, u2], new HashSet<int>(), WordBand.Long))!;
        var second = (await Source.DrawAsync([u1, u2], new HashSet<int> { first.Id }, WordBand.Long))!;

        Assert.Equal((once, oldest), (first.Id, second.Id));
    }

    [Fact]
    public async Task Draw_RecordsSeenForEveryPlayer_AndSkipsUsedInGame()
    {
        var (u1, u2) = (await NewUser(), await NewUser());
        var ids = await Ids(WordBand.Medium);
        var used = ids.Skip(1).ToHashSet();

        var w = (await Source.DrawAsync([u1, u2], used, WordBand.Medium))!;

        Assert.Equal(ids[0], w.Id);
        var seenBy = await Db(db => db.SeenWords.Where(s => s.WordId == w.Id).Select(s => s.UserId).ToListAsync());
        Assert.Contains(u1, seenBy);
        Assert.Contains(u2, seenBy);
    }

    [Fact]
    public async Task Draw_FallsBackToOtherBands_ThenNull()
    {
        var u = await NewUser();
        var all = await All();
        var used = all.Where(w => KarisikRules.BandOf(w.Text.Length) != WordBand.Medium).Select(w => w.Id).ToHashSet();
        var medium = all.Where(w => !used.Contains(w.Id)).Select(w => w.Id).ToList();
        used.UnionWith(medium.Skip(1));

        var w = (await Source.DrawAsync([u], used, WordBand.Long))!;
        Assert.Equal(medium[0], w.Id);

        used.Add(w.Id);
        Assert.Null(await Source.DrawAsync([u], used, WordBand.Short));
    }
}
