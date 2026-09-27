using System.Net;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using ParqueSur.Users.Contracts.Authorization;
using ParqueSur.Testing;

namespace ParqueSur.API.Tests;

/// <summary>Validación del access token (Program.cs): firma, issuer, audience, vencimiento, claim de rol y <c>sub</c>.</summary>
public class JwtValidationTests(ApiFixture fixture) : ApiTest(fixture)
{
    private const string AdminEndpoint = "/api/Memberships/stats";

    /// <summary>Token armado a mano con la configuración de la fixture, salvo lo que se indique.</summary>
    private static string Token(
        string? sub = null, string key = ApiFixture.JwtKey, string issuer = ApiFixture.JwtIssuer, string audience = ApiFixture.JwtAudience,
        TimeSpan? expiresIn = null, string roleClaimType = Roles.ClaimType, params string[] roles)
    {
        var expires = TestClock.Start.UtcDateTime.Add(expiresIn ?? TimeSpan.FromMinutes(15));
        List<Claim> claims = [.. roles.Select(r => new Claim(roleClaimType, r))];
        if (sub is not null)
            claims.Add(new Claim(JwtRegisteredClaimNames.Sub, sub));

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            IssuedAt = expires.AddHours(-1),
            NotBefore = expires.AddHours(-1),
            Expires = expires,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256),
            Subject = new ClaimsIdentity(claims),
        });
    }

    private async Task<HttpStatusCode> Get(string token, string url = AdminEndpoint) =>
        (await WithToken(token).GetAsync(url, Ct)).StatusCode;

    [Fact]
    public async Task ValidToken_WithAdminRole_IsAccepted() =>
        Assert.Equal(HttpStatusCode.OK, await Get(Token(Guid.NewGuid().ToString(), roles: Roles.Admin)));

    [Fact]
    public async Task ValidToken_WithoutRole_IsForbidden() =>
        Assert.Equal(HttpStatusCode.Forbidden, await Get(Token(Guid.NewGuid().ToString())));

    [Fact]
    public async Task RoleInStandardClaimType_IsNotRecognized() =>
        // La API lee los roles del claim "role" (RoleClaimType), no del de ClaimTypes.Role
        Assert.Equal(HttpStatusCode.Forbidden, await Get(Token(Guid.NewGuid().ToString(), roleClaimType: ClaimTypes.Role, roles: Roles.Admin)));

    public static TheoryData<string> InvalidTokens => new()
    {
        Token(Guid.NewGuid().ToString(), key: "otra-clave-distinta-de-la-api-de-32-caracteres", roles: Roles.Admin),
        Token(Guid.NewGuid().ToString(), issuer: "Otro", roles: Roles.Admin),
        Token(Guid.NewGuid().ToString(), audience: "Otro", roles: Roles.Admin),
        Token(Guid.NewGuid().ToString(), expiresIn: TimeSpan.FromMinutes(-5), roles: Roles.Admin),
        "no-es-un-jwt",
    };

    [Theory]
    [MemberData(nameof(InvalidTokens))]
    public async Task InvalidToken_IsUnauthorized(string token) =>
        Assert.Equal(HttpStatusCode.Unauthorized, await Get(token));

    [Fact]
    public async Task ExpiredWithinClockSkew_IsStillAccepted() =>
        // ClockSkew de 30 segundos en Program.cs
        Assert.Equal(HttpStatusCode.OK, await Get(Token(Guid.NewGuid().ToString(), expiresIn: TimeSpan.FromSeconds(-10), roles: Roles.Admin)));

    [Fact]
    public async Task RefreshTokenAsBearer_IsUnauthorized()
    {
        var user = await SignIn("juana@parquesur.test");

        Assert.Equal(HttpStatusCode.Unauthorized, await Get(user.Tokens.RefreshToken, "/api/Auth/me"));
    }

    [Theory]
    [InlineData("/api/Auth/me")]
    [InlineData("/api/Memberships/me")]
    [InlineData("/api/Coaches/me")]
    public async Task TokenWithoutUserId_IsUnauthorizedWhereTheUserIsNeeded(string url) =>
        Assert.Equal(HttpStatusCode.Unauthorized, await Get(Token(sub: null), url));

    [Fact]
    public async Task TokenOfUnknownUser_GetsNotFoundForProfile() =>
        Assert.Equal(HttpStatusCode.NotFound, await Get(Token(Guid.NewGuid().ToString()), "/api/Auth/me"));
}
