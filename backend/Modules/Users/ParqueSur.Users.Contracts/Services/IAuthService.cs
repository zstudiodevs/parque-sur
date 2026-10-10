using ParqueSur.Shared.ResultPattern;
using ParqueSur.Users.Contracts.Dtos;

namespace ParqueSur.Users.Contracts.Services;

public interface IAuthService
{
    Task<OperationResult<Guid>> RegisterAsync(CreateUserRequest request, CancellationToken cancellationToken);
    Task<OperationResult<AuthTokensResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<OperationResult<AuthTokensResponse>> RefreshAsync(string refreshToken, CancellationToken cancellationToken);
    Task<OperationResult<bool>> LogoutAsync(Guid userId, string refreshToken, CancellationToken cancellationToken);
    Task<OperationResult<bool>> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken);
    Task<OperationResult<UserDto>> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Manda el enlace para elegir una contraseña nueva. Siempre es un éxito: no revela si el email existe.</summary>
    Task<OperationResult<bool>> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken);

    /// <summary>Cambia la contraseña con el token del enlace y cierra todas las sesiones.</summary>
    Task<OperationResult<bool>> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken);
}
