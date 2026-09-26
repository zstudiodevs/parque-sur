using Microsoft.Extensions.Logging;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Users.Application.Authentication;
using ParqueSur.Users.Application.Extensions;
using ParqueSur.Users.Contracts.Dtos;
using ParqueSur.Users.Contracts.Repositories;
using ParqueSur.Users.Contracts.Services;

namespace ParqueSur.Users.Application.Services;

internal class AuthService(
    ILogger<AuthService> logger,
    IUsersRepository usersRepository,
    IAuthRepository authRepository,
    JwtTokenGenerator jwtTokenGenerator) : IAuthService
{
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
            return OperationResult<AuthTokensResponse>.Failure(ex.Message);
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
