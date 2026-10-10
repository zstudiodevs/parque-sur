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

    /// <summary>
    /// Guarda el pedido de una contraseña nueva y devuelve a quién mandarle el enlace; <c>null</c> si no hay un usuario
    /// con ese email o si ya pidió otro hace muy poco (en ambos casos no se manda nada).
    /// </summary>
    Task<UserDto?> CreatePasswordReset(string email, string tokenHash, DateTime expiresAt, CancellationToken cancellationToken);

    /// <summary>Cambia la contraseña con el token del email (una sola vez) y devuelve el Id del usuario.</summary>
    Task<Guid> ResetPassword(string tokenHash, string newPassword, CancellationToken cancellationToken);
}
