using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ParqueSur.API.Controllers;
using ParqueSur.Shared.Enums;
using ParqueSur.Testing;
using ParqueSur.Users.Contracts.Authorization;
using ParqueSur.Users.Contracts.Dtos;

namespace ParqueSur.API.Tests;

/// <summary>Registro, login, refresh, logout, cambio de contraseña y perfil (Users responde con status fijo por endpoint).</summary>
public class AuthEndpointsTests(ApiFixture fixture) : ApiTest(fixture)
{
    private Task<HttpResponseMessage> Refresh(string? refreshToken)
    {
        HttpRequestMessage request = new(HttpMethod.Post, "/api/Auth/refresh");
        if (refreshToken is not null)
            request.Headers.Add(AuthController.RefreshTokenHeader, refreshToken);
        return Anonymous().SendAsync(request, Ct);
    }

    // --- Registro --------------------------------------------------------------------------------

    [Fact]
    public async Task Register_CreatesUserAndReturnsItsId()
    {
        var userId = await Register(NewUser("juana@parquesur.test"));
        var tokens = await Login("juana@parquesur.test");

        var me = await Read<UserDto>(await WithToken(tokens.AccessToken).GetAsync("/api/Auth/me", Ct));

        Assert.Equal((userId, "juana@parquesur.test", Gender.Female), (me.Id, me.Email, me.Gender));
        Assert.NotNull(me.PrivacyPolicyAcceptedAt);
    }

    [Fact]
    public async Task Register_WithoutAcceptingThePrivacyPolicy_ReturnsBadRequest()
    {
        var response = await Anonymous().PostAsJsonAsync(
            "/api/Auth/register", NewUser("juana@parquesur.test") with { AcceptPrivacyPolicy = false }, Json, Ct);

        var problem = await Problem(response, HttpStatusCode.BadRequest);
        Assert.Contains("privacy policy", problem.Detail, StringComparison.OrdinalIgnoreCase);
        await AssertStatus(await Anonymous().PostAsJsonAsync(
            "/api/Auth/login", new LoginRequest("juana@parquesur.test", Password), Json, Ct), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UserDto_SerializesEnumsAsStringsAndDatesAsIsoDates()
    {
        var user = await SignIn("juana@parquesur.test");

        using var json = JsonDocument.Parse(await user.Client.GetStringAsync("/api/Auth/me", Ct));

        Assert.Equal("Female", json.RootElement.GetProperty("gender").GetString());
        Assert.Equal("1990-05-20", json.RootElement.GetProperty("birthDate").GetString());
    }

    [Fact]
    public async Task Register_RepeatedEmail_ReturnsBadRequest()
    {
        await Register(NewUser("juana@parquesur.test"));

        var response = await Anonymous().PostAsJsonAsync("/api/Auth/register", NewUser("JUANA@parquesur.test"), Json, Ct);

        var problem = await Problem(response, HttpStatusCode.BadRequest);
        Assert.Contains("juana@parquesur.test", problem.Detail, StringComparison.OrdinalIgnoreCase);
        Assert.Null(CodeOf(problem));
    }

    [Fact]
    public async Task Register_InvalidData_ReturnsBadRequest()
    {
        var response = await Anonymous().PostAsJsonAsync("/api/Auth/register", NewUser("sin-arroba"), Json, Ct);

        await Problem(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Register_UnknownEnumValue_IsRejectedByModelBinding()
    {
        var body = JsonContent.Create(new
        {
            firstName = "Juana", lastName = "Pérez", address = "Av. Siempre Viva 742", city = "Rosario", birthDate = "1990-05-20",
            gender = "Otro", email = "juana@parquesur.test", phoneNumber = "+5491123456789", password = Password,
        });

        var response = await Anonymous().PostAsync("/api/Auth/register", body, Ct);

        await Problem(response, HttpStatusCode.BadRequest);
    }

    // --- Login -----------------------------------------------------------------------------------

    [Fact]
    public async Task Login_ReturnsTokensWithConfiguredLifetimes()
    {
        await Register(NewUser("juana@parquesur.test"));

        var tokens = await Login("juana@parquesur.test");

        var start = TestClock.Start.UtcDateTime;
        Assert.InRange(tokens.AccessTokenExpiresAt, start.AddMinutes(15), Fixture.Clock.UtcNow.AddMinutes(15));
        Assert.InRange(tokens.RefreshTokenExpiresAt, start.AddDays(7), Fixture.Clock.UtcNow.AddDays(7));
    }

    [Fact]
    public async Task AccessToken_ExpiresWithTheClockAndRefreshStillWorks()
    {
        var user = await SignIn("juana@parquesur.test");

        // 15 minutos de vida + 30 segundos de tolerancia (ClockSkew)
        Fixture.Clock.SetUtcNow(user.Tokens.AccessTokenExpiresAt.AddSeconds(31));

        await AssertStatus(await user.Client.GetAsync("/api/Auth/me", Ct), HttpStatusCode.Unauthorized);
        var tokens = await Read<AuthTokensResponse>(await Refresh(user.Tokens.RefreshToken));
        await AssertStatus(await WithToken(tokens.AccessToken).GetAsync("/api/Auth/me", Ct), HttpStatusCode.OK);
    }

    [Fact]
    public async Task RefreshToken_ExpiresAfterItsLifetime()
    {
        var user = await SignIn("juana@parquesur.test");

        Fixture.Clock.SetUtcNow(user.Tokens.RefreshTokenExpiresAt.AddSeconds(1));

        await Problem(await Refresh(user.Tokens.RefreshToken), HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("juana@parquesur.test", "Otra123!")]
    [InlineData("nadie@parquesur.test", Password)]
    public async Task Login_InvalidCredentials_ReturnsUnauthorized(string email, string password)
    {
        await Register(NewUser("juana@parquesur.test"));

        var response = await Anonymous().PostAsJsonAsync("/api/Auth/login", new LoginRequest(email, password), Json, Ct);

        await Problem(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_AfterFiveWrongPasswords_ReturnsTooManyRequestsWithTheLockedOutCode()
    {
        await Register(NewUser("juana@parquesur.test"));
        for (var i = 0; i < 4; i++)
            await Problem(await Anonymous().PostAsJsonAsync(
                "/api/Auth/login", new LoginRequest("juana@parquesur.test", "Otra123!"), Json, Ct), HttpStatusCode.Unauthorized);

        var fifth = await Anonymous().PostAsJsonAsync("/api/Auth/login", new LoginRequest("juana@parquesur.test", "Otra123!"), Json, Ct);
        var withTheRightPassword = await Anonymous().PostAsJsonAsync("/api/Auth/login", new LoginRequest("juana@parquesur.test", Password), Json, Ct);

        await Problem(fifth, HttpStatusCode.TooManyRequests, AuthErrorCodes.AccountLockedOut);
        await Problem(withTheRightPassword, HttpStatusCode.TooManyRequests, AuthErrorCodes.AccountLockedOut);
    }

    // --- Refresh y logout ------------------------------------------------------------------------

    [Fact]
    public async Task Refresh_ReturnsNewPairThatWorks()
    {
        var user = await SignIn("juana@parquesur.test");

        var tokens = await Read<AuthTokensResponse>(await Refresh(user.Tokens.RefreshToken));

        Assert.NotEqual(user.Tokens.RefreshToken, tokens.RefreshToken);
        await AssertStatus(await WithToken(tokens.AccessToken).GetAsync("/api/Auth/me", Ct), HttpStatusCode.OK);
    }

    [Fact]
    public async Task Refresh_ReusingRotatedToken_ClosesAllSessions()
    {
        var user = await SignIn("juana@parquesur.test");
        var rotated = await Read<AuthTokensResponse>(await Refresh(user.Tokens.RefreshToken));

        await Problem(await Refresh(user.Tokens.RefreshToken), HttpStatusCode.Unauthorized);

        // Posible robo: también se revocó el token que se emitió al rotar
        await Problem(await Refresh(rotated.RefreshToken), HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public async Task Refresh_WithoutHeader_ReturnsUnauthorized(string? header)
    {
        var problem = await Problem(await Refresh(header), HttpStatusCode.Unauthorized);

        Assert.Equal($"Missing {AuthController.RefreshTokenHeader} header.", problem.Detail);
    }

    [Fact]
    public async Task Logout_RevokesTheRefreshToken()
    {
        var user = await SignIn("juana@parquesur.test");
        HttpRequestMessage request = new(HttpMethod.Post, "/api/Auth/logout");
        request.Headers.Add(AuthController.RefreshTokenHeader, user.Tokens.RefreshToken);

        await AssertStatus(await user.Client.SendAsync(request, Ct), HttpStatusCode.NoContent);

        await Problem(await Refresh(user.Tokens.RefreshToken), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_WithoutHeader_IsNoContent()
    {
        var user = await SignIn("juana@parquesur.test");

        await AssertStatus(await user.Client.PostAsync("/api/Auth/logout", null, Ct), HttpStatusCode.NoContent);
    }

    // --- Contraseña y perfil ---------------------------------------------------------------------

    [Fact]
    public async Task ChangePassword_ReplacesPasswordAndClosesSessions()
    {
        var user = await SignIn("juana@parquesur.test");

        var response = await user.Client.PostAsJsonAsync("/api/Auth/change-password", new ChangePasswordRequest(Password, "Nueva456?"), Json, Ct);

        await AssertStatus(response, HttpStatusCode.NoContent);
        await Problem(await Anonymous().PostAsJsonAsync("/api/Auth/login", new LoginRequest(user.Email, Password), Json, Ct), HttpStatusCode.Unauthorized);
        await Login(user.Email, "Nueva456?");
        await Problem(await Refresh(user.Tokens.RefreshToken), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ChangePassword_WrongCurrent_ReturnsBadRequest()
    {
        var user = await SignIn("juana@parquesur.test");

        var response = await user.Client.PostAsJsonAsync("/api/Auth/change-password", new ChangePasswordRequest("Otra123!", "Nueva456?"), Json, Ct);

        await Problem(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateProfile_SavesAndReturnsUser()
    {
        var user = await SignIn("juana@parquesur.test");
        UpdateProfileRequest request = new("Ana", "Gómez", "Calle Falsa", "123", null, "Funes", new DateOnly(1985, 1, 2), Gender.Female, "+5493411234567");

        var updated = await Read<UserDto>(await user.Client.PutAsJsonAsync("/api/Users/me", request, Json, Ct));

        Assert.Equal(("Ana", "Funes"), (updated.FirstName, updated.City));
        Assert.Equal(updated, await Read<UserDto>(await user.Client.GetAsync("/api/Auth/me", Ct)));
    }

    [Fact]
    public async Task Register_NormalizesNamesAndAddress()
    {
        var request = NewUser("maria@parquesur.test", firstName: "  MARIA del carmen", lastName: "de la FUENTE") with
        {
            Street = "9 DE JULIO", StreetNumber = "0123", Unit = "4b", City = "san nicolás de los arroyos",
        };
        await Register(request);
        var tokens = await Login("maria@parquesur.test");

        var user = await Read<UserDto>(await WithToken(tokens.AccessToken).GetAsync("/api/Auth/me", Ct));

        Assert.Equal(("Maria del Carmen", "De la Fuente"), (user.FirstName, user.LastName));
        Assert.Equal(("9 de Julio", "123", "4B", "San Nicolás de los Arroyos"), (user.Street, user.StreetNumber, user.Unit, user.City));
        Assert.Equal("San Nicolás de los Arroyos - 9 de Julio 123 - 4B", user.Address);
    }

    [Fact]
    public async Task UpdateProfile_InvalidData_ReturnsBadRequest()
    {
        var user = await SignIn("juana@parquesur.test");
        UpdateProfileRequest request = new("A", "Gómez", "Calle Falsa", "123", null, "Funes", new DateOnly(1985, 1, 2), Gender.Female, "+5493411234567");

        await Problem(await user.Client.PutAsJsonAsync("/api/Users/me", request, Json, Ct), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task NewRole_AppearsAfterRefresh()
    {
        var user = await SignIn("juana@parquesur.test");
        await GrantAdmin(user.UserId);

        // El access token vigente no cambia: el rol se lee en el login y en el refresh
        await AssertStatus(await user.Client.GetAsync("/api/Memberships/stats", Ct), HttpStatusCode.Forbidden);
        var tokens = await Read<AuthTokensResponse>(await Refresh(user.Tokens.RefreshToken));
        await AssertStatus(await WithToken(tokens.AccessToken).GetAsync("/api/Memberships/stats", Ct), HttpStatusCode.OK);
    }
}
