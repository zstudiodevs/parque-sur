using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using ParqueSur.Notifications.Contracts.Email;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.Infrastructure;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Shared.Time;
using ParqueSur.Users.Application.Authentication;
using ParqueSur.Users.Application.Extensions;
using ParqueSur.Users.Contracts.Authorization;
using ParqueSur.Users.Contracts.Dtos;
using ParqueSur.Users.Contracts.Repositories;
using ParqueSur.Users.Contracts.Services;

namespace ParqueSur.Users.Application.Services;

internal class AuthService(
    ILogger<AuthService> logger,
    IUsersRepository usersRepository,
    IAuthRepository authRepository,
    JwtTokenGenerator jwtTokenGenerator,
    IEmailSender emailSender,
    AppUrls appUrls,
    ClubClock clock) : IAuthService
{
    private const int PasswordResetTokenBytes = 32;

    /// <summary>Cuánto vale el enlace del email para elegir una contraseña nueva.</summary>
    public static readonly TimeSpan PasswordResetLifetime = TimeSpan.FromHours(1);

    public async Task<OperationResult<Guid>> RegisterAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var newUserId = await usersRepository.CreateUser(request, cancellationToken);
            return OperationResult<Guid>.Success(newUserId);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogUserCreationFailed(request.Email, ex);
            return OperationResult<Guid>.Failure(ex.Message);
        }
    }

    public async Task<OperationResult<AuthTokensResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var user = await authRepository.ValidateCredentials(request, cancellationToken);
            var refreshToken = jwtTokenGenerator.GenerateRefreshToken();
            await authRepository.AddRefreshToken(user.Id, refreshToken.Hash, refreshToken.ExpiresAt, cancellationToken);

            var roles = await authRepository.GetUserRoles(user.Id, cancellationToken);
            var accessToken = jwtTokenGenerator.GenerateAccessToken(user, roles);
            return OperationResult<AuthTokensResponse>.Success(JwtTokenGenerator.ToResponse(accessToken, refreshToken));
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogLoginFailed(request.Email, ex);
            // La cuenta bloqueada lleva su código: la API responde 429 (el resto del login, 401 con el mensaje)
            var failure = OperationResult<AuthTokensResponse>.Failure(ex);
            return failure.ErrorCode == AuthErrorCodes.AccountLockedOut
                ? failure
                : OperationResult<AuthTokensResponse>.Failure(ex.Message);
        }
    }

    public async Task<OperationResult<AuthTokensResponse>> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        try
        {
            var newRefreshToken = jwtTokenGenerator.GenerateRefreshToken();
            var user = await authRepository.RotateRefreshToken(
                JwtTokenGenerator.HashRefreshToken(refreshToken),
                newRefreshToken.Hash,
                newRefreshToken.ExpiresAt,
                cancellationToken);

            var roles = await authRepository.GetUserRoles(user.Id, cancellationToken);
            var accessToken = jwtTokenGenerator.GenerateAccessToken(user, roles);
            return OperationResult<AuthTokensResponse>.Success(JwtTokenGenerator.ToResponse(accessToken, newRefreshToken));
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogRefreshFailed(ex);
            return OperationResult<AuthTokensResponse>.Failure(ex.Message);
        }
    }

    public async Task<OperationResult<bool>> LogoutAsync(Guid userId, string refreshToken, CancellationToken cancellationToken)
    {
        try
        {
            await authRepository.RevokeRefreshToken(userId, JwtTokenGenerator.HashRefreshToken(refreshToken), cancellationToken);
            return OperationResult<bool>.Success(true);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogLogoutFailed(userId, ex);
            return OperationResult<bool>.Failure(ex.Message);
        }
    }

    public async Task<OperationResult<bool>> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await authRepository.ChangePassword(userId, request, cancellationToken);
            await authRepository.RevokeAllRefreshTokens(userId, cancellationToken);
            return OperationResult<bool>.Success(true);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogChangePasswordFailed(userId, ex);
            return OperationResult<bool>.Failure(ex.Message);
        }
    }

    public async Task<OperationResult<bool>> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var token = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(PasswordResetTokenBytes));
            var user = await authRepository.CreatePasswordReset(
                request.Email, JwtTokenGenerator.HashRefreshToken(token), clock.UtcNow + PasswordResetLifetime, cancellationToken);
            if (user is not null)
                await emailSender.SendAsync(PasswordResetEmail(user, appUrls.Link($"/reset-password?token={token}")), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // La respuesta es la misma haya o no cuenta: un fallo solo se registra
            logger.LogForgotPasswordFailed(ex);
        }
        return OperationResult<bool>.Success(true);
    }

    public async Task<OperationResult<bool>> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var userId = await authRepository.ResetPassword(JwtTokenGenerator.HashRefreshToken(request.Token ?? string.Empty), request.NewPassword ?? string.Empty, cancellationToken);
            await authRepository.RevokeAllRefreshTokens(userId, cancellationToken);
            return OperationResult<bool>.Success(true);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogResetPasswordFailed(ex);
            return OperationResult<bool>.Failure(ex.Message);
        }
    }

    internal static EmailMessage PasswordResetEmail(UserDto user, string link) => EmailTemplates.Build(
        user.Email,
        "Elige una contraseña nueva",
        [
            EmailTemplates.Greeting(user.FirstName),
            "Recibimos un pedido para cambiar la contraseña de tu cuenta de Parque Sur. Para elegir una nueva, usa el enlace de abajo (vale por una hora y una sola vez).",
            "Si no lo pediste tú, ignora este email: tu contraseña sigue siendo la misma.",
        ],
        ("Elegir contraseña nueva", link),
        "Club Parque Sur");

    public async Task<OperationResult<UserDto>> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        try
        {
            var user = await usersRepository.GetUserById(userId, cancellationToken);
            return OperationResult<UserDto>.Success(user);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogGetUserFailed(userId, ex);
            return OperationResult<UserDto>.Failure(ex.Message);
        }
    }
}
