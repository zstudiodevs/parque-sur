using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.JsonWebTokens;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Notifications.Contracts.Email;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Infrastructure;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Users.Application.Authentication;
using ParqueSur.Users.Application.Services;
using ParqueSur.Users.Contracts.Authorization;
using ParqueSur.Users.Contracts.Dtos;
using ParqueSur.Users.Contracts.Repositories;
using ParqueSur.Users.Domain.Exceptions;
using ParqueSur.Testing;
using ParqueSur.Users.Persistence.Exceptions;
using static ParqueSur.Users.Application.Tests.JwtTokenGeneratorTests;

namespace ParqueSur.Users.Application.Tests;

public class AuthServiceTests
{
    private readonly IUsersRepository usersRepository = Substitute.For<IUsersRepository>();
    private readonly IAuthRepository authRepository = Substitute.For<IAuthRepository>();
    private readonly IEmailSender emailSender = Substitute.For<IEmailSender>();
    private readonly TestClock clock = new();
    private readonly AuthService service;

    public AuthServiceTests()
    {
        service = new AuthService(
            NullLogger<AuthService>.Instance, usersRepository, authRepository, Generator(), emailSender,
            new AppUrls("https://club.test"), clock.Club);
    }

    private static readonly CreateUserRequest NewUser =
        new("Juana", "Pérez", "Av. Siempre Viva", "742", null, "Rosario", new DateOnly(1990, 5, 20), Gender.Female,
            "juana@parquesur.test", "+5491123456789", "Secreta123!", AcceptPrivacyPolicy: true);

    private static void AssertFailure<T>(OperationResult<T> result, Exception exception)
    {
        Assert.False(result.IsSuccess);
        // Users responde con status fijo por endpoint: solo el mensaje, sin tipo ni código
        Assert.Equal(exception.Message, result.ErrorMessage);
        Assert.Equal(OperationErrorType.Validation, result.ErrorType);
        Assert.Null(result.ErrorCode);
    }

    // --- Registro --------------------------------------------------------------------------------

    [Fact]
    public async Task Register_ReturnsNewUserId()
    {
        var id = Guid.NewGuid();
        usersRepository.CreateUser(NewUser, Arg.Any<CancellationToken>()).Returns(id);

        var result = await service.RegisterAsync(NewUser, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(id, result.Value);
    }

    public static TheoryData<Exception> ExpectedErrors => new()
    {
        new UserCreationFailedException(["Email 'juana@parquesur.test' is already taken."]),
        new EmailInvalidFormatException("sin-arroba"),
    };

    [Theory]
    [MemberData(nameof(ExpectedErrors))]
    public async Task Register_DomainOrPersistenceError_ReturnsFailure(Exception exception)
    {
        usersRepository.CreateUser(NewUser, Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        var result = await service.RegisterAsync(NewUser, CancellationToken.None);

        AssertFailure(result, exception);
    }

    [Fact]
    public async Task Register_UnexpectedError_Propagates()
    {
        usersRepository.CreateUser(NewUser, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("BD caída"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.RegisterAsync(NewUser, CancellationToken.None));
    }

    // --- Login -----------------------------------------------------------------------------------

    [Fact]
    public async Task Login_ReturnsTokensAndStoresRefreshTokenHash()
    {
        LoginRequest request = new(User.Email, "Secreta123!");
        authRepository.ValidateCredentials(request, Arg.Any<CancellationToken>()).Returns(User);
        authRepository.GetUserRoles(User.Id, Arg.Any<CancellationToken>()).Returns([Roles.Admin]);

        var result = await service.LoginAsync(request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var tokens = result.Value!;
        await authRepository.Received(1).AddRefreshToken(
            User.Id, JwtTokenGenerator.HashRefreshToken(tokens.RefreshToken), tokens.RefreshTokenExpiresAt, Arg.Any<CancellationToken>());
        var identity = (await Validate(tokens.AccessToken)).ClaimsIdentity;
        Assert.Equal(User.Id.ToString(), identity.FindFirst(JwtRegisteredClaimNames.Sub)?.Value);
        Assert.Equal([Roles.Admin], identity.FindAll(Roles.ClaimType).Select(c => c.Value));
    }

    [Fact]
    public async Task Login_InvalidCredentials_ReturnsFailureWithoutIssuingTokens()
    {
        LoginRequest request = new(User.Email, "Otra123!");
        var exception = new InvalidCredentialsException(User.Email);
        authRepository.ValidateCredentials(request, Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        var result = await service.LoginAsync(request, CancellationToken.None);

        AssertFailure(result, exception);
        await authRepository.DidNotReceiveWithAnyArgs().AddRefreshToken(default, default!, default, CancellationToken.None);
    }

    [Fact]
    public async Task Login_LockedAccount_ReturnsFailureWithTheLockedOutCode()
    {
        LoginRequest request = new(User.Email, "Secreta123!");
        var exception = new AccountLockedOutException(User.Email, DateTimeOffset.UtcNow.AddMinutes(15));
        authRepository.ValidateCredentials(request, Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        var result = await service.LoginAsync(request, CancellationToken.None);

        // La API responde 429 con el código (el resto del login, 401 solo con el mensaje)
        Assert.False(result.IsSuccess);
        Assert.Equal((exception.Message, AuthErrorCodes.AccountLockedOut), (result.ErrorMessage, result.ErrorCode));
        await authRepository.DidNotReceiveWithAnyArgs().AddRefreshToken(default, default!, default, CancellationToken.None);
    }

    // --- Refresh ---------------------------------------------------------------------------------

    [Fact]
    public async Task Refresh_RotatesByHashAndReturnsNewPair()
    {
        const string oldToken = "token-anterior";
        authRepository
            .RotateRefreshToken(JwtTokenGenerator.HashRefreshToken(oldToken), Arg.Any<string>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(User);
        authRepository.GetUserRoles(User.Id, Arg.Any<CancellationToken>()).Returns([Roles.Admin]);

        var result = await service.RefreshAsync(oldToken, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var tokens = result.Value!;
        Assert.NotEqual(oldToken, tokens.RefreshToken);
        await authRepository.Received(1).RotateRefreshToken(
            JwtTokenGenerator.HashRefreshToken(oldToken),
            JwtTokenGenerator.HashRefreshToken(tokens.RefreshToken),
            tokens.RefreshTokenExpiresAt,
            Arg.Any<CancellationToken>());
        Assert.Equal([Roles.Admin], (await Validate(tokens.AccessToken)).ClaimsIdentity.FindAll(Roles.ClaimType).Select(c => c.Value));
    }

    [Fact]
    public async Task Refresh_InvalidToken_ReturnsFailure()
    {
        var exception = new InvalidRefreshTokenException();
        authRepository
            .RotateRefreshToken(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(exception);

        var result = await service.RefreshAsync("no-existe", CancellationToken.None);

        AssertFailure(result, exception);
        await authRepository.DidNotReceiveWithAnyArgs().GetUserRoles(default, CancellationToken.None);
    }

    // --- Logout y contraseña ---------------------------------------------------------------------

    [Fact]
    public async Task Logout_RevokesTokenByHash()
    {
        var result = await service.LogoutAsync(User.Id, "mi-token", CancellationToken.None);

        Assert.True(result.IsSuccess);
        await authRepository.Received(1).RevokeRefreshToken(User.Id, JwtTokenGenerator.HashRefreshToken("mi-token"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Logout_PersistenceError_ReturnsFailure()
    {
        var exception = new UserNotFoundException(User.Id);
        authRepository.RevokeRefreshToken(User.Id, Arg.Any<string>(), Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        AssertFailure(await service.LogoutAsync(User.Id, "mi-token", CancellationToken.None), exception);
    }

    [Fact]
    public async Task ChangePassword_ChangesAndThenRevokesAllTokens()
    {
        ChangePasswordRequest request = new("Secreta123!", "Nueva456?");

        var result = await service.ChangePasswordAsync(User.Id, request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Received.InOrder(() =>
        {
            authRepository.ChangePassword(User.Id, request, Arg.Any<CancellationToken>());
            authRepository.RevokeAllRefreshTokens(User.Id, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task ChangePassword_Failed_DoesNotRevokeTokens()
    {
        ChangePasswordRequest request = new("Incorrecta1!", "Nueva456?");
        var exception = new PasswordChangeFailedException(["Incorrect password."]);
        authRepository.ChangePassword(User.Id, request, Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        var result = await service.ChangePasswordAsync(User.Id, request, CancellationToken.None);

        AssertFailure(result, exception);
        await authRepository.DidNotReceiveWithAnyArgs().RevokeAllRefreshTokens(default, CancellationToken.None);
    }

    // --- Usuario actual --------------------------------------------------------------------------

    [Fact]
    public async Task GetCurrentUser_ReturnsUser()
    {
        usersRepository.GetUserById(User.Id, Arg.Any<CancellationToken>()).Returns(User);

        var result = await service.GetCurrentUserAsync(User.Id, CancellationToken.None);

        Assert.Equal(User, result.Value);
    }

    [Fact]
    public async Task GetCurrentUser_NotFound_ReturnsFailure()
    {
        var exception = new UserNotFoundException(User.Id);
        usersRepository.GetUserById(User.Id, Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        AssertFailure(await service.GetCurrentUserAsync(User.Id, CancellationToken.None), exception);
    }

    // --- Recuperar la contraseña -----------------------------------------------------------------

    /// <summary>El token del enlace del email que se encoló.</summary>
    private string SentToken()
    {
        var message = (EmailMessage)Assert.Single(emailSender.ReceivedCalls()).GetArguments()[0]!;
        var match = System.Text.RegularExpressions.Regex.Match(message.TextBody, @"https://club\.test/reset-password\?token=([A-Za-z0-9_-]+)");
        Assert.True(match.Success, message.TextBody);
        return match.Groups[1].Value;
    }

    [Fact]
    public async Task ForgotPassword_SavesTheHashAndEmailsTheLinkWithTheToken()
    {
        string? savedHash = null;
        authRepository.CreatePasswordReset("juana@parquesur.test", Arg.Do<string>(h => savedHash = h), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(User);

        var result = await service.ForgotPasswordAsync(new ForgotPasswordRequest("juana@parquesur.test"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var token = SentToken();
        // En la BD solo el hash (el mismo SHA-256 que los refresh tokens)
        Assert.Equal(JwtTokenGenerator.HashRefreshToken(token), savedHash);
        Assert.Equal(43, token.Length);
        await emailSender.Received(1).SendAsync(
            Arg.Is<EmailMessage>(m => m.To == User.Email && m.Subject == "Elige una contraseña nueva" && m.TextBody.StartsWith($"Hola, {User.FirstName}:")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ForgotPassword_LinkExpiresInOneHour()
    {
        await service.ForgotPasswordAsync(new ForgotPasswordRequest("juana@parquesur.test"), CancellationToken.None);

        var expiresAt = (DateTime)Assert.Single(authRepository.ReceivedCalls()).GetArguments()[2]!;
        Assert.InRange(expiresAt - TestClock.Start.UtcDateTime, TimeSpan.FromHours(1), TimeSpan.FromHours(1) + TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task ForgotPassword_EachRequestHasAnotherToken()
    {
        var hashes = new List<string>();
        authRepository.CreatePasswordReset(Arg.Any<string>(), Arg.Do<string>(hashes.Add), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns((UserDto?)null);

        await service.ForgotPasswordAsync(new ForgotPasswordRequest("juana@parquesur.test"), CancellationToken.None);
        await service.ForgotPasswordAsync(new ForgotPasswordRequest("juana@parquesur.test"), CancellationToken.None);

        Assert.Equal(2, hashes.Distinct().Count());
    }

    [Fact]
    public async Task ForgotPassword_UnknownEmailOrThrottled_SucceedsWithoutEmail()
    {
        authRepository.CreatePasswordReset(default!, default!, default, default).ReturnsForAnyArgs((UserDto?)null);

        var result = await service.ForgotPasswordAsync(new ForgotPasswordRequest("nadie@parquesur.test"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        await emailSender.DidNotReceiveWithAnyArgs().SendAsync(default!, CancellationToken.None);
    }

    [Fact]
    public async Task ForgotPassword_RepositoryFails_StillSucceeds()
    {
        authRepository.CreatePasswordReset(default!, default!, default, default).ThrowsAsyncForAnyArgs(new InvalidOperationException("Sin conexión"));

        var result = await service.ForgotPasswordAsync(new ForgotPasswordRequest("juana@parquesur.test"), CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task ForgotPassword_Cancelled_Propagates()
    {
        authRepository.CreatePasswordReset(default!, default!, default, default).ThrowsAsyncForAnyArgs(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            service.ForgotPasswordAsync(new ForgotPasswordRequest("juana@parquesur.test"), CancellationToken.None));
    }

    [Fact]
    public void PasswordResetEmail_HasTheLinkAndTheWarning()
    {
        var message = AuthService.PasswordResetEmail(User, "https://club.test/reset-password?token=abc");

        Assert.Equal(User.Email, message.To);
        Assert.Contains("https://club.test/reset-password?token=abc", message.TextBody);
        Assert.Contains("vale por una hora", message.TextBody);
        Assert.Contains("Si no lo pediste tú", message.TextBody);
        Assert.Contains("href=\"https://club.test/reset-password?token=abc\"", message.HtmlBody);
    }

    [Fact]
    public async Task ResetPassword_ChangesWithTheHashAndThenRevokesAllTokens()
    {
        authRepository.ResetPassword(JwtTokenGenerator.HashRefreshToken("token"), "Nueva456?", Arg.Any<CancellationToken>()).Returns(User.Id);

        var result = await service.ResetPasswordAsync(new ResetPasswordRequest("token", "Nueva456?"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Received.InOrder(() =>
        {
            authRepository.ResetPassword(JwtTokenGenerator.HashRefreshToken("token"), "Nueva456?", Arg.Any<CancellationToken>());
            authRepository.RevokeAllRefreshTokens(User.Id, Arg.Any<CancellationToken>());
        });
    }

    public static TheoryData<Exception> ResetErrors => new()
    {
        new InvalidPasswordResetTokenException(),
        new PasswordChangeFailedException(["Passwords must be at least 8 characters."]),
    };

    [Theory]
    [MemberData(nameof(ResetErrors))]
    public async Task ResetPassword_Failed_ReturnsFailureWithoutRevoking(Exception exception)
    {
        authRepository.ResetPassword(default!, default!, default).ThrowsAsyncForAnyArgs(exception);

        var result = await service.ResetPasswordAsync(new ResetPasswordRequest("token", "x"), CancellationToken.None);

        AssertFailure(result, exception);
        await authRepository.DidNotReceiveWithAnyArgs().RevokeAllRefreshTokens(default, CancellationToken.None);
    }

    [Fact]
    public async Task ResetPassword_UnexpectedError_Propagates()
    {
        authRepository.ResetPassword(default!, default!, default).ThrowsAsyncForAnyArgs(new InvalidOperationException("Sin conexión"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ResetPasswordAsync(new ResetPasswordRequest("token", "Nueva456?"), CancellationToken.None));
    }
}
