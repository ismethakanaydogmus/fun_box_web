using System.Security.Cryptography;
using FunBox.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace FunBox.Api.Auth;

public static class TagGenerator
{
    public const int Min = 1000, Max = 9999;

    public static async Task<int> NextAsync(AppDbContext db, CancellationToken ct)
    {
        for (var i = 0; i < 50; i++)
        {
            var tag = RandomNumberGenerator.GetInt32(Min, Max + 1);
            if (!await db.Users.AnyAsync(u => u.Tag == tag, ct)) return tag;
        }

        // Nearly full: take the first free tag in order.
        var used = await db.Users.Select(u => u.Tag).OrderBy(t => t).ToListAsync(ct);
        var expected = Min;
        foreach (var t in used)
        {
            if (t != expected) break;
            expected++;
        }
        return expected <= Max ? expected : throw new InvalidOperationException("Tüm kullanıcı etiketleri dolu.");
    }
}
