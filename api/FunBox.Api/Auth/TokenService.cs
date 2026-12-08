using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FunBox.Api.Data;
using Microsoft.IdentityModel.Tokens;

namespace FunBox.Api.Auth;

public class TokenService(IConfiguration config, TimeProvider time)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    public static SymmetricSecurityKey KeyFrom(IConfiguration config)
    {
        var key = config["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key ayarlanmamış.");
        var bytes = Encoding.UTF8.GetBytes(key);
        if (bytes.Length < 32) throw new InvalidOperationException("Jwt:Key en az 32 bayt olmalı.");
        return new SymmetricSecurityKey(bytes);
    }

    public string Create(User u)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var token = new JwtSecurityToken(
            claims: [new Claim(JwtRegisteredClaimNames.Sub, u.Id.ToString()), new Claim("name", u.Username)],
            notBefore: now,
            expires: now + Lifetime,
            signingCredentials: new SigningCredentials(KeyFrom(config), SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public static class ClaimsExtensions
{
    public static Guid UserId(this ClaimsPrincipal p) =>
        Guid.Parse(p.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? p.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
