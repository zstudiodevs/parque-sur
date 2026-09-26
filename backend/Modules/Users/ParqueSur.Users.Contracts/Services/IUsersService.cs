using ParqueSur.Shared.ResultPattern;
using ParqueSur.Users.Contracts.Dtos;

namespace ParqueSur.Users.Contracts.Services;

public interface IUsersService
{
    Task<OperationResult<UserDto>> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken);
}
