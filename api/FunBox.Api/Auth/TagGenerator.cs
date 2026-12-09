using System.Security.Cryptography;

namespace FunBox.Api.Auth;

/// <summary>The #tag shown after a username. Usernames are unique on their own, so tags may repeat across users.</summary>
public static class TagGenerator
{
    public const int Min = 1000, Max = 9999;

    public static int Next() => RandomNumberGenerator.GetInt32(Min, Max + 1);
}
