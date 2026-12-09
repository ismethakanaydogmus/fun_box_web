using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using FunBox.Api.Common;

namespace FunBox.Api.Tests;

[Collection("api")]
public class ProfileTests(ApiFactory api)
{
    private static string Uniq() => "p" + Guid.NewGuid().ToString("N")[..10];

    private static byte[] Webp(int size = 64)
    {
        var bytes = new byte[size];
        Encoding.ASCII.GetBytes("RIFF").CopyTo(bytes, 0);
        BitConverter.GetBytes(size - 8).CopyTo(bytes, 4);
        Encoding.ASCII.GetBytes("WEBP").CopyTo(bytes, 8);
        return bytes;
    }

    private static MultipartFormDataContent File(byte[] bytes, string type = "image/webp")
    {
        var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue(type);
        return new MultipartFormDataContent { { content, "file", "avatar.webp" } };
    }

    private async Task<(HttpClient client, UserDto user)> NewUser()
    {
        var reg = await api.RegisterAsync(Uniq());
        return (api.CreateAuthedClient(reg.Token), reg.User);
    }

    [Fact]
    public async Task SetPreset_Valid_UpdatesAvatar()
    {
        var (c, _) = await NewUser();

        var res = await c.PutAsJsonAsync("/api/me/avatar/preset", new { key = "a07" });

        var user = await res.Content.ReadFromJsonAsync<UserDto>();
        Assert.Equal(new AvatarDto("preset", "a07"), user!.Avatar);
    }

    [Theory]
    [InlineData("a25")]
    [InlineData("x01")]
    [InlineData("a00")]
    public async Task SetPreset_Invalid_Returns400(string key)
    {
        var (c, _) = await NewUser();
        var res = await c.PutAsJsonAsync("/api/me/avatar/preset", new { key });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task UploadAvatar_Valid_StoresAndReturnsUrl()
    {
        var (c, _) = await NewUser();

        var res = await c.PostAsync("/api/me/avatar/upload", File(Webp()));

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var user = await res.Content.ReadFromJsonAsync<UserDto>();
        Assert.Equal("upload", user!.Avatar.Kind);
        Assert.Contains(user.Avatar.Value, api.Avatars.Uploaded);
    }

    [Fact]
    public async Task UploadAvatar_Jpeg_IsAccepted_AndStoredAsJpeg()
    {
        // iPhone Safari can't encode WebP, so the phone sends a JPEG instead.
        var (c, _) = await NewUser();
        var jpeg = new byte[64];
        new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }.CopyTo(jpeg, 0);

        var res = await c.PostAsync("/api/me/avatar/upload", File(jpeg, "image/jpeg"));

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var user = await res.Content.ReadFromJsonAsync<UserDto>();
        Assert.EndsWith(".jpg", user!.Avatar.Value);
        Assert.Contains(user.Avatar.Value, api.Avatars.Uploaded);
    }

    [Fact]
    public async Task UploadAvatar_InvalidFile_Returns400_KeepsOld()
    {
        var (c, _) = await NewUser();
        await c.PutAsJsonAsync("/api/me/avatar/preset", new { key = "a03" });
        var deletedBefore = api.Avatars.Deleted.Count;

        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 0, 0 };
        var pngRes = await c.PostAsync("/api/me/avatar/upload", File(png));
        var bigRes = await c.PostAsync("/api/me/avatar/upload", File(Webp(301 * 1024)));
        var me = await c.GetFromJsonAsync<UserDto>("/api/me");

        Assert.Equal(HttpStatusCode.BadRequest, pngRes.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, bigRes.StatusCode);
        Assert.Equal(new AvatarDto("preset", "a03"), me!.Avatar);
        Assert.Equal(deletedBefore, api.Avatars.Deleted.Count);
    }

    [Fact]
    public async Task UploadAvatar_HugeRequest_RejectedBeforeBuffering()
    {
        var (c, _) = await NewUser();
        var uploadsBefore = api.Avatars.Uploaded.Count;
        var res = await c.PostAsync("/api/me/avatar/upload", File(Webp(2 * 1024 * 1024)));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, res.StatusCode);
        Assert.Equal(uploadsBefore, api.Avatars.Uploaded.Count);
    }

    [Fact]
    public async Task ReplacingUpload_DeletesPrevious()
    {
        var (c, _) = await NewUser();
        var first = (await (await c.PostAsync("/api/me/avatar/upload", File(Webp()))).Content.ReadFromJsonAsync<UserDto>())!;

        await c.PostAsync("/api/me/avatar/upload", File(Webp()));

        Assert.Contains(first.Avatar.Value, api.Avatars.Deleted);
    }

    [Fact]
    public async Task RemoveAvatar_ResetsToNone_AndDeletesUpload()
    {
        var (c, _) = await NewUser();
        var up = (await (await c.PostAsync("/api/me/avatar/upload", File(Webp()))).Content.ReadFromJsonAsync<UserDto>())!;

        var res = await c.DeleteAsync("/api/me/avatar");

        var user = await res.Content.ReadFromJsonAsync<UserDto>();
        Assert.Equal(new AvatarDto("none", null), user!.Avatar);
        Assert.Contains(up.Avatar.Value, api.Avatars.Deleted);
    }

    [Fact]
    public async Task ConcurrentUploads_LeaveNoOrphanedFiles()
    {
        var (c, _) = await NewUser();
        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => c.PostAsync("/api/me/avatar/upload", File(Webp()))));
        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        var me = (await c.GetFromJsonAsync<UserDto>("/api/me"))!;
        var prefix = me.Avatar.Value![..me.Avatar.Value!.LastIndexOf('/')];

        var uploaded = api.Avatars.Uploaded.Where(u => u.StartsWith(prefix)).ToList();
        var kept = uploaded.Where(u => !api.Avatars.Deleted.Contains(u)).ToList();

        Assert.Equal(8, uploaded.Count);
        Assert.Equal([me.Avatar.Value], kept); // every file but the current avatar was deleted
    }

    [Fact]
    public async Task Upload_IsRateLimitedPerUser()
    {
        var (c, _) = await NewUser();
        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 11; i++) codes.Add((await c.PostAsync("/api/me/avatar/upload", File(Webp()))).StatusCode);

        Assert.All(codes.Take(10), s => Assert.Equal(HttpStatusCode.OK, s));
        Assert.Equal(HttpStatusCode.TooManyRequests, codes[10]);
    }
}
