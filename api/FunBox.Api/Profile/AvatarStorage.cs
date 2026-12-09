using System.Net.Http.Headers;

namespace FunBox.Api.Profile;

/// <summary>An image format the avatar upload accepts, told apart by its first bytes.</summary>
public sealed record AvatarFormat(string ContentType, string Extension)
{
    public static readonly AvatarFormat Webp = new("image/webp", "webp");
    public static readonly AvatarFormat Jpeg = new("image/jpeg", "jpg");

    public static AvatarFormat? Detect(ReadOnlySpan<byte> b) =>
        b.Length >= 12 && b[..4].SequenceEqual("RIFF"u8) && b[8..12].SequenceEqual("WEBP"u8) ? Webp
        : b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF ? Jpeg
        : null;
}

public interface IAvatarStorage
{
    Task<string> UploadAsync(Guid userId, Stream image, AvatarFormat format, CancellationToken ct);
    Task DeleteAsync(string publicUrl, CancellationToken ct);
}

/// <summary>Supabase Storage via its REST API; bucket "avatars" must be public.</summary>
public class SupabaseAvatarStorage(HttpClient http, IConfiguration config) : IAvatarStorage
{
    private const string Bucket = "avatars";
    private string BaseUrl => (config["Supabase:Url"] ?? throw new InvalidOperationException("Supabase:Url ayarlanmamış.")).TrimEnd('/');
    private string Key => config["Supabase:ServiceKey"] ?? throw new InvalidOperationException("Supabase:ServiceKey ayarlanmamış.");
    private string PublicPrefix => $"{BaseUrl}/storage/v1/object/public/{Bucket}/";

    public async Task<string> UploadAsync(Guid userId, Stream image, AvatarFormat format, CancellationToken ct)
    {
        var path = $"{userId}/{Guid.NewGuid()}.{format.Extension}";
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/storage/v1/object/{Bucket}/{path}")
        {
            Content = new StreamContent(image),
        };
        req.Content.Headers.ContentType = new MediaTypeHeaderValue(format.ContentType);
        Authorize(req);
        req.Headers.Add("x-upsert", "false");
        req.Headers.CacheControl = new CacheControlHeaderValue { MaxAge = TimeSpan.FromDays(365) };
        using var res = await http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
        return PublicPrefix + path;
    }

    public async Task DeleteAsync(string publicUrl, CancellationToken ct)
    {
        if (!publicUrl.StartsWith(PublicPrefix, StringComparison.Ordinal)) return;
        var path = publicUrl[PublicPrefix.Length..];
        using var req = new HttpRequestMessage(HttpMethod.Delete, $"{BaseUrl}/storage/v1/object/{Bucket}/{path}");
        Authorize(req);
        using var res = await http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
    }

    private void Authorize(HttpRequestMessage req)
    {
        req.Headers.Add("apikey", Key);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Key);
    }
}
