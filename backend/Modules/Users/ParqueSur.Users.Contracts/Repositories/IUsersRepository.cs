using ParqueSur.Users.Contracts.Dtos;

namespace ParqueSur.Users.Contracts.Repositories;

public interface IUsersRepository
{
    Task<Guid> CreateUser(CreateUserRequest request, CancellationToken cancellationToken);
    Task<UserDto> GetUserById(Guid userId, CancellationToken cancellationToken);
    Task<UserDto> UpdateProfile(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken);
    Task<UserDto> SetWhatsAppConsent(Guid userId, bool consent, CancellationToken cancellationToken);
}
