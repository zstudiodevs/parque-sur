using ParqueSur.Users.Contracts.Dtos;

namespace ParqueSur.Users.Contracts.Repositories;

public interface IUsersRepository
{
    Task<Guid> CreateUser(CreateUserRequest request, CancellationToken cancellationToken);
}
