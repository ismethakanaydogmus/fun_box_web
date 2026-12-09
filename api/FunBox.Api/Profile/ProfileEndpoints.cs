using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.RegularExpressions;
using FunBox.Api.Auth;
using FunBox.Api.Common;
using FunBox.Api.Data;
using Microsoft.AspNetCore.Mvc;

namespace FunBox.Api.Profile;

public record PresetBody(string? Key);

public static partial class ProfileEndpoints
{
    public const int MaxUploadBytes = 300 * 1024;
    private const int MaxRequestBytes = MaxUploadBytes + 64 * 1024; // room for multipart framing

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

        g.MapPost("/upload", async (HttpContext http, AppDbContext db, IAvatarStorage storage, ILogger<PresetBody> log, CancellationToken ct) =>
        {
            // Check the declared size before buffering the form; Kestrel's limit below covers chunked bodies.
            if (http.Request.ContentLength > MaxRequestBytes)
                return Results.Json(new ErrorResponse("Fotoğraf en fazla 300 KB olabilir."), statusCode: StatusCodes.Status413PayloadTooLarge);
            if (!http.Request.HasFormContentType) return Results.BadRequest(new ErrorResponse("Fotoğraf seçilmedi."));
            var file = (await http.Request.ReadFormAsync(ct)).Files.GetFile("file");
            if (file is null || file.Length == 0 || file.Length > MaxUploadBytes)
                return Results.BadRequest(new ErrorResponse("Fotoğraf en fazla 300 KB olabilir."));

            await using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer, ct);
            if (!IsWebp(buffer.GetBuffer().AsSpan(0, (int)buffer.Length)))
                return Results.BadRequest(new ErrorResponse("Fotoğraf biçimi desteklenmiyor."));

            buffer.Position = 0;
            var url = await storage.UploadAsync(http.User.UserId(), buffer, ct);
            return await SetAvatar(http, db, storage, log, "upload", url, ct);
        }).DisableAntiforgery()
          .RequireRateLimiting("avatar")
          // Reject oversized bodies before the form is buffered (the free instance has 512 MB).
          .WithMetadata(new RequestSizeLimitAttribute(MaxRequestBytes));

        g.MapDelete("", async (HttpContext http, AppDbContext db, IAvatarStorage storage, ILogger<PresetBody> log, CancellationToken ct) =>
            await SetAvatar(http, db, storage, log, null, null, ct));
    }

    private static bool IsWebp(ReadOnlySpan<byte> b) =>
        b.Length >= 12 && b[..4].SequenceEqual("RIFF"u8) && b[8..12].SequenceEqual("WEBP"u8);

    private static async Task<IResult> SetAvatar(HttpContext http, AppDbContext db, IAvatarStorage storage, ILogger log,
        string? kind, string? value, CancellationToken ct)
    {
        var id = http.User.UserId();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            if (kind == "upload") await TryDelete(storage, log, value!, ct);
            return Results.Unauthorized();
        }

        // Change it only if nobody changed it since we read it; otherwise a parallel request won and our file must go.
        var (oldKind, oldValue) = (user.AvatarKind, user.AvatarValue);
        var changed = await db.Users
            .Where(u => u.Id == id && u.AvatarKind == oldKind && u.AvatarValue == oldValue)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.AvatarKind, kind).SetProperty(u => u.AvatarValue, value), ct);
        if (changed == 0)
        {
            if (kind == "upload") await TryDelete(storage, log, value!, ct);
            var current = await db.Users.AsNoTracking().FirstAsync(u => u.Id == id, ct);
            return Results.Ok(current.ToDto());
        }

        if (oldKind == "upload" && oldValue is not null && oldValue != value) await TryDelete(storage, log, oldValue, ct);
        user.AvatarKind = kind;
        user.AvatarValue = value;
        return Results.Ok(user.ToDto());
    }

    private static async Task TryDelete(IAvatarStorage storage, ILogger log, string url, CancellationToken ct)
    {
        try { await storage.DeleteAsync(url, ct); }
        catch (Exception e) { log.LogWarning(e, "Avatar silinemedi: {Url}", url); }
    }
}
