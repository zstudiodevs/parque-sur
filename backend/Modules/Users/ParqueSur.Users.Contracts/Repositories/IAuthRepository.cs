using ParqueSur.Users.Contracts.Dtos;

namespace ParqueSur.Users.Contracts.Repositories;

public interface IAuthRepository
{
    Task<UserDto> ValidateCredentials(LoginRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> GetUserRoles(Guid userId, CancellationToken cancellationToken);
    Task ChangePassword(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken);
    Task AddRefreshToken(Guid userId, string tokenHash, DateTime expiresAt, CancellationToken cancellationToken);
    Task<UserDto> RotateRefreshToken(string oldTokenHash, string newTokenHash, DateTime expiresAt, CancellationToken cancellationToken);
    Task RevokeRefreshToken(Guid userId, string tokenHash, CancellationToken cancellationToken);
    Task RevokeAllRefreshTokens(Guid userId, CancellationToken cancellationToken);
}
