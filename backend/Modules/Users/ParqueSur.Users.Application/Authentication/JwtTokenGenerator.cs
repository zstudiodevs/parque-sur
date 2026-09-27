using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using ParqueSur.Shared.Time;
using ParqueSur.Users.Contracts.Authorization;
using ParqueSur.Users.Contracts.Dtos;

namespace ParqueSur.Users.Application.Authentication;

internal record AccessToken(string Token, DateTime ExpiresAt);

internal record GeneratedRefreshToken(string Token, string Hash, DateTime ExpiresAt);

internal class JwtTokenGenerator(IOptions<JwtOptions> options, ClubClock clock)
{
    private const int RefreshTokenBytes = 64;

    private readonly JsonWebTokenHandler tokenHandler = new();

    public AccessToken GenerateAccessToken(UserDto user, IEnumerable<string> roles)
    {
        var jwtOptions = options.Value;
        var now = clock.UtcNow;
        var expiresAt = now.AddMinutes(jwtOptions.AccessTokenExpirationMinutes);
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwtOptions.Issuer,
            IssuedAt = now,
            NotBefore = now,
            Audience = jwtOptions.Audience,
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256),
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                .. roles.Select(role => new Claim(Roles.ClaimType, role)),
            ]),
        };

        return new AccessToken(tokenHandler.CreateToken(descriptor), expiresAt);
    }

    public GeneratedRefreshToken GenerateRefreshToken()
    {
        var token = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(RefreshTokenBytes));
        var expiresAt = clock.UtcNow.AddDays(options.Value.RefreshTokenExpirationDays);
        return new GeneratedRefreshToken(token, HashRefreshToken(token), expiresAt);
    }

    public static string HashRefreshToken(string refreshToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));

    public static AuthTokensResponse ToResponse(AccessToken accessToken, GeneratedRefreshToken refreshToken) => new(
        accessToken.Token,
        accessToken.ExpiresAt,
        refreshToken.Token,
        refreshToken.ExpiresAt);
}
