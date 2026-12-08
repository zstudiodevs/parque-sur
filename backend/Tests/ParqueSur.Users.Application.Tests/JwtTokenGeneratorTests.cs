using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Time;
using ParqueSur.Testing;
using ParqueSur.Users.Application.Authentication;
using ParqueSur.Users.Contracts.Authorization;
using ParqueSur.Users.Contracts.Dtos;

namespace ParqueSur.Users.Application.Tests;

public class JwtTokenGeneratorTests
{
    internal static readonly JwtOptions Settings = new()
    {
        Key = "clave-de-prueba-de-al-menos-32-caracteres",
        Issuer = "ParqueSur.API",
        Audience = "ParqueSur.Frontend",
        AccessTokenExpirationMinutes = 15,
        RefreshTokenExpirationDays = 7,
    };

    internal static readonly UserDto User =
        new(Guid.NewGuid(), "Juana", "Pérez", "juana@parquesur.test", "Rosario - Av. Siempre Viva 742", "Rosario", "Av. Siempre Viva", "742", null,
            new DateOnly(1990, 5, 20), Gender.Female, "+5491123456789");

    /// <summary>Con el reloj del sistema (por defecto) los tokens se pueden validar; con uno de test, los instantes son exactos.</summary>
    internal static JwtTokenGenerator Generator(JwtOptions? settings = null, ClubClock? clock = null) =>
        new(Options.Create(settings ?? Settings), clock ?? new ClubClock(TimeProvider.System, ClubClock.FindTimeZone(null)));

    private static JwtOptions With(int? accessMinutes = null, int? refreshDays = null) => new()
    {
        Key = Settings.Key,
        Issuer = Settings.Issuer,
        Audience = Settings.Audience,
        AccessTokenExpirationMinutes = accessMinutes ?? Settings.AccessTokenExpirationMinutes,
        RefreshTokenExpirationDays = refreshDays ?? Settings.RefreshTokenExpirationDays,
    };

    /// <summary>Valida el token como lo hace la API (Program.cs).</summary>
    internal static Task<TokenValidationResult> Validate(string token, string? key = null) =>
        new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = Settings.Issuer,
            ValidAudience = Settings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key ?? Settings.Key)),
            RoleClaimType = Roles.ClaimType,
        });

    // --- Access token ----------------------------------------------------------------------------

    [Fact]
    public async Task GenerateAccessToken_IsValidWithConfiguredKeyIssuerAndAudience()
    {
        var token = Generator().GenerateAccessToken(User, []);

        var result = await Validate(token.Token);

        Assert.True(result.IsValid, result.Exception?.Message);
    }

    [Fact]
    public async Task GenerateAccessToken_WithAnotherKey_IsInvalid()
    {
        var token = Generator().GenerateAccessToken(User, []);

        var result = await Validate(token.Token, key: "otra-clave-de-prueba-de-32-caracteres!!");

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task GenerateAccessToken_CarriesUserClaimsAndOneRoleClaimPerRole()
    {
        var token = Generator().GenerateAccessToken(User, [Roles.Admin, "Otro"]);

        var identity = (await Validate(token.Token)).ClaimsIdentity;

        Assert.Equal(User.Id.ToString(), identity.FindFirst(JwtRegisteredClaimNames.Sub)?.Value);
        Assert.Equal(User.Email, identity.FindFirst(JwtRegisteredClaimNames.Email)?.Value);
        Assert.True(Guid.TryParse(identity.FindFirst(JwtRegisteredClaimNames.Jti)?.Value, out _));
        Assert.Equal([Roles.Admin, "Otro"], identity.FindAll(Roles.ClaimType).Select(c => c.Value));
        Assert.True(new ClaimsPrincipal(identity).IsInRole(Roles.Admin));
    }

    [Fact]
    public void GenerateAccessToken_WithoutRoles_HasNoRoleClaims()
    {
        var token = Generator().GenerateAccessToken(User, []);

        Assert.DoesNotContain(new JsonWebToken(token.Token).Claims, c => c.Type == Roles.ClaimType);
    }

    [Fact]
    public void GenerateAccessToken_EachTokenHasItsOwnId()
    {
        var generator = Generator();

        var first = new JsonWebToken(generator.GenerateAccessToken(User, []).Token).Id;
        var second = new JsonWebToken(generator.GenerateAccessToken(User, []).Token).Id;

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void GenerateAccessToken_IsIssuedNowAndExpiresAfterConfiguredMinutes()
    {
        var clock = new TestClock();

        var token = Generator(With(accessMinutes: 30), clock.Club).GenerateAccessToken(User, []);

        var jwt = new JsonWebToken(token.Token);
        Assert.Equal(TestClock.Start.UtcDateTime.AddMinutes(30), token.ExpiresAt);
        Assert.Equal((TestClock.Start.UtcDateTime, TestClock.Start.UtcDateTime), (jwt.IssuedAt, jwt.ValidFrom));
        Assert.Equal(token.ExpiresAt, jwt.ValidTo);
    }

    // --- Refresh token ---------------------------------------------------------------------------

    [Fact]
    public void GenerateRefreshToken_Is64RandomBytesInBase64Url()
    {
        var token = Generator().GenerateRefreshToken();

        Assert.Equal(64, Base64UrlEncoder.DecodeBytes(token.Token).Length);
        Assert.DoesNotContain('+', token.Token);
        Assert.DoesNotContain('/', token.Token);
        Assert.DoesNotContain('=', token.Token);
    }

    [Fact]
    public void GenerateRefreshToken_IsDifferentEachTime()
    {
        var generator = Generator();

        Assert.NotEqual(generator.GenerateRefreshToken().Token, generator.GenerateRefreshToken().Token);
    }

    [Fact]
    public void GenerateRefreshToken_CarriesItsHashAndExpiration()
    {
        var token = Generator(With(refreshDays: 30), new TestClock().Club).GenerateRefreshToken();

        Assert.Equal(JwtTokenGenerator.HashRefreshToken(token.Token), token.Hash);
        Assert.Equal(TestClock.Start.UtcDateTime.AddDays(30), token.ExpiresAt);
    }

    [Fact]
    public void HashRefreshToken_IsSha256InHex()
    {
        // SHA-256("abc"), vector de prueba del estándar
        Assert.Equal(
            "BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD",
            JwtTokenGenerator.HashRefreshToken("abc"));
    }

    [Fact]
    public void ToResponse_MapsBothTokens()
    {
        var generator = Generator();
        var access = generator.GenerateAccessToken(User, []);
        var refresh = generator.GenerateRefreshToken();

        var response = JwtTokenGenerator.ToResponse(access, refresh);

        Assert.Equal(new AuthTokensResponse(access.Token, access.ExpiresAt, refresh.Token, refresh.ExpiresAt), response);
    }
}
