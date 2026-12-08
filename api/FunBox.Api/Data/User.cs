using FunBox.Api.Common;

namespace FunBox.Api.Data;

public class User
{
    public Guid Id { get; set; }
    public required string Username { get; set; }
    public required string UsernameNormalized { get; set; }
    public int Tag { get; set; }
    public string PasswordHash { get; set; } = "";
    public string? AvatarKind { get; set; }
    public string? AvatarValue { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public UserDto ToDto() => new(Id, Username, Tag, new AvatarDto(AvatarKind ?? "none", AvatarValue));
}
