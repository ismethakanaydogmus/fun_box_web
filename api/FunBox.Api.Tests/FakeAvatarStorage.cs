using System.Collections.Concurrent;
using FunBox.Api.Profile;

namespace FunBox.Api.Tests;

public class FakeAvatarStorage : IAvatarStorage
{
    public ConcurrentBag<string> Uploaded { get; } = [];
    public ConcurrentBag<string> Deleted { get; } = [];

    public async Task<string> UploadAsync(Guid userId, Stream image, AvatarFormat format, CancellationToken ct)
    {
        await image.CopyToAsync(Stream.Null, ct);
        var url = $"https://fake.storage/avatars/{userId}/{Guid.NewGuid()}.{format.Extension}";
        Uploaded.Add(url);
        return url;
    }

    public Task DeleteAsync(string publicUrl, CancellationToken ct)
    {
        Deleted.Add(publicUrl);
        return Task.CompletedTask;
    }
}
