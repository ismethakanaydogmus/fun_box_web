using System.Text;
using System.Text.RegularExpressions;
using FunBox.Api.Auth;
using FunBox.Api.Common;
using FunBox.Api.Data;

namespace FunBox.Api.Profile;

public record PresetBody(string? Key);

public static partial class ProfileEndpoints
{
    public const int MaxUploadBytes = 300 * 1024;

    [GeneratedRegex("^a(0[1-9]|1[0-9]|2[0-4])$")]
    private static partial Regex PresetKey();

    public static void MapProfile(this WebApplication app)
    {
        var g = app.MapGroup("/api/me/avatar").RequireAuthorization();

        g.MapPut("/preset", async (PresetBody body, HttpContext http, AppDbContext db, IAvatarStorage storage, ILogger<PresetBody> log, CancellationToken ct) =>
        {
            if (body.Key is null || !PresetKey().IsMatch(body.Key))
                return Results.BadRequest(new ErrorResponse("Geçersiz avatar."));
            return await SetAvatar(http, db, storage, log, "preset", body.Key, ct);
        });

        g.MapPost("/upload", async (IFormFile? file, HttpContext http, AppDbContext db, IAvatarStorage storage, ILogger<PresetBody> log, CancellationToken ct) =>
        {
            if (file is null || file.Length == 0 || file.Length > MaxUploadBytes)
                return Results.BadRequest(new ErrorResponse("Fotoğraf en fazla 300 KB olabilir."));

            await using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer, ct);
            if (!IsWebp(buffer.GetBuffer().AsSpan(0, (int)buffer.Length)))
                return Results.BadRequest(new ErrorResponse("Fotoğraf biçimi desteklenmiyor."));

            buffer.Position = 0;
            var url = await storage.UploadAsync(http.User.UserId(), buffer, ct);
            return await SetAvatar(http, db, storage, log, "upload", url, ct);
        }).DisableAntiforgery();

        g.MapDelete("", async (HttpContext http, AppDbContext db, IAvatarStorage storage, ILogger<PresetBody> log, CancellationToken ct) =>
            await SetAvatar(http, db, storage, log, null, null, ct));
    }

    private static bool IsWebp(ReadOnlySpan<byte> b) =>
        b.Length >= 12 && b[..4].SequenceEqual("RIFF"u8) && b[8..12].SequenceEqual("WEBP"u8);

    private static async Task<IResult> SetAvatar(HttpContext http, AppDbContext db, IAvatarStorage storage, ILogger log,
        string? kind, string? value, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([http.User.UserId()], ct);
        if (user is null) return Results.Unauthorized();

        var oldUpload = user.AvatarKind == "upload" ? user.AvatarValue : null;
        user.AvatarKind = kind;
        user.AvatarValue = value;
        await db.SaveChangesAsync(ct);

        if (oldUpload is not null && oldUpload != value)
        {
            try { await storage.DeleteAsync(oldUpload, ct); }
            catch (Exception e) { log.LogWarning(e, "Eski avatar silinemedi: {Url}", oldUpload); }
        }

        return Results.Ok(user.ToDto());
    }
}
