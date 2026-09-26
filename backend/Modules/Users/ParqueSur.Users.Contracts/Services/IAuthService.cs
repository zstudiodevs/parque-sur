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
}
