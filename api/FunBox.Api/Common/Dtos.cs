namespace FunBox.Api.Common;

public record AvatarDto(string Kind, string? Value);          // Kind: "none" | "preset" | "upload"
public record UserDto(Guid Id, string Username, int Tag, AvatarDto Avatar);
public record AuthResponse(string Token, UserDto User);
public record ErrorResponse(string Error);
