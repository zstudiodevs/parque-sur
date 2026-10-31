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
    public async Task<OperationResult<UserDto>> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var user = await usersRepository.UpdateProfile(userId, request, cancellationToken);
            return OperationResult<UserDto>.Success(user);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogUpdateProfileFailed(userId, ex);
            return OperationResult<UserDto>.Failure(ex.Message);
        }
    }

    public async Task<OperationResult<UserDto>> SetWhatsAppConsentAsync(Guid userId, bool consent, CancellationToken cancellationToken)
    {
        try
        {
            var user = await usersRepository.SetWhatsAppConsent(userId, consent, cancellationToken);
            return OperationResult<UserDto>.Success(user);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogSetWhatsAppConsentFailed(userId, ex);
            return OperationResult<UserDto>.Failure(ex.Message);
        }
    }
}
