using System.Net;
using FunBox.Api.Profile;
using Microsoft.Extensions.Configuration;

namespace FunBox.Api.Tests;

public class SupabaseAvatarStorageTests
{
    private sealed class Recorder : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    private static (SupabaseAvatarStorage storage, Recorder rec) Create()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Supabase:Url"] = "https://abc.supabase.co/",
            ["Supabase:ServiceKey"] = "secret-key",
        }).Build();
        var rec = new Recorder();
        return (new SupabaseAvatarStorage(new HttpClient(rec), config), rec);
    }

    [Fact]
    public async Task Upload_PostsToUserFolder_WithKeyHeaders_ReturnsPublicUrl()
    {
        var (storage, rec) = Create();
        var userId = Guid.NewGuid();

        var url = await storage.UploadAsync(userId, new MemoryStream([1, 2, 3]), AvatarFormat.Webp, default);

        var req = Assert.Single(rec.Requests);
        Assert.Equal(HttpMethod.Post, req.Method);
        Assert.StartsWith($"https://abc.supabase.co/storage/v1/object/avatars/{userId}/", req.RequestUri!.ToString());
        Assert.EndsWith(".webp", req.RequestUri.ToString());
        Assert.Equal("secret-key", req.Headers.GetValues("apikey").Single());
        Assert.Equal("Bearer secret-key", req.Headers.Authorization!.ToString());
        Assert.Equal("image/webp", req.Content!.Headers.ContentType!.MediaType);
        Assert.Equal(url.Replace("/object/public/avatars/", "/object/avatars/"), req.RequestUri.ToString());
    }

    [Fact]
    public async Task Upload_Jpeg_UsesJpgPathAndType()
    {
        var (storage, rec) = Create();

        await storage.UploadAsync(Guid.NewGuid(), new MemoryStream([1, 2, 3]), AvatarFormat.Jpeg, default);

        var req = Assert.Single(rec.Requests);
        Assert.EndsWith(".jpg", req.RequestUri!.ToString());
        Assert.Equal("image/jpeg", req.Content!.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task Delete_OwnUrl_DeletesObjectPath()
    {
        var (storage, rec) = Create();

        await storage.DeleteAsync("https://abc.supabase.co/storage/v1/object/public/avatars/u1/x.webp", default);

        var req = Assert.Single(rec.Requests);
        Assert.Equal(HttpMethod.Delete, req.Method);
        Assert.Equal("https://abc.supabase.co/storage/v1/object/avatars/u1/x.webp", req.RequestUri!.ToString());
    }

    [Fact]
    public async Task Delete_ForeignUrl_DoesNothing()
    {
        var (storage, rec) = Create();
        await storage.DeleteAsync("https://evil.example/storage/v1/object/public/avatars/u1/x.webp", default);
        Assert.Empty(rec.Requests);
    }
}
