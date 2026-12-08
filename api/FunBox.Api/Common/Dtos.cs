namespace FunBox.Api.Common;

public record AvatarDto(string Kind, string? Value);          // Kind: "none" | "preset" | "upload"
public record UserDto(Guid Id, string Username, int Tag, AvatarDto Avatar);
public record AuthResponse(string Token, UserDto User);
public record ErrorResponse(string Error);
public record FriendDto(UserDto User, string Status);          // Status: "offline" | "online" | "inRoom"
public record FriendRequestDto(Guid Id, UserDto From, UserDto To, DateTimeOffset CreatedAt);
public record FriendsResponse(List<FriendDto> Friends, List<FriendRequestDto> Incoming, List<FriendRequestDto> Outgoing);
public record PlayerView(UserDto User, bool Connected, bool IsHost);
public record RoomView(string Code, List<PlayerView> Players, string? SelectedGame, string Phase, object? Game, long Version); // Phase: "lobby" | "playing"
public record InviteDto(Guid Id, UserDto From, string RoomCode, DateTimeOffset ExpiresAt);
