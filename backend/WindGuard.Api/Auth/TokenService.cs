using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using WindGuard.Api.Domain;

namespace WindGuard.Api.Auth;

public sealed record TokenResponse(
    string AccessToken, string RefreshToken, string TokenType, int ExpiresInSeconds,
    string Role, int UserId);

public sealed class TokenService(JwtOptions options)
{
    public static string HashRefreshToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public (TokenResponse Response, StoredRefreshToken Stored) Issue(AppUser user)
    {
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(options.AccessMinutes);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey));
        var signing = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim("role", user.Role),
                new Claim("ver", user.TokenVersion.ToString())
            ],
            notBefore: now,
            expires: expires,
            signingCredentials: signing);

        // 384 bits of CSPRNG entropy; only SHA-256 hash is stored in MySQL.
        var refresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var stored = new StoredRefreshToken
        {
            UserId = user.Id,
            TokenHash = HashRefreshToken(refresh),
            ExpiresAtUtc = now.AddDays(options.RefreshDays),
            CreatedAtUtc = now
        };

        return (new TokenResponse(
            new JwtSecurityTokenHandler().WriteToken(jwt),
            refresh, "Bearer", options.AccessMinutes * 60, user.Role, user.Id), stored);
    }
}
