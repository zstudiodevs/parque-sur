using Microsoft.Extensions.Logging;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Users.Application.Extensions;
using ParqueSur.Users.Contracts.Dtos;
using ParqueSur.Users.Contracts.Repositories;
using ParqueSur.Users.Contracts.Services;

namespace ParqueSur.Users.Application.Services;

internal class UsersService(
    ILogger<UsersService> logger,
    IUsersRepository usersRepository) : IUsersService
{
    public async Task<OperationResult<Guid>> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken)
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
}
