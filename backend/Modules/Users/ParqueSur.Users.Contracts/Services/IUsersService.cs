using ParqueSur.Shared.ResultPattern;
using ParqueSur.Users.Contracts.Dtos;

namespace ParqueSur.Users.Contracts.Services;

public interface IUsersService
{
    Task<OperationResult<Guid>> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken);
}
