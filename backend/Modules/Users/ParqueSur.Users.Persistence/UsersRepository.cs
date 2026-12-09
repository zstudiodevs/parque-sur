using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using ParqueSur.Shared.Time;
using ParqueSur.Users.Contracts.Dtos;
using ParqueSur.Users.Contracts.Repositories;
using ParqueSur.Users.Domain.Entities;
using ParqueSur.Users.Domain.Exceptions;
using ParqueSur.Users.Persistence.Exceptions;
using ParqueSur.Users.Persistence.Extensions;
using ParqueSur.Users.Persistence.Mappings;

namespace ParqueSur.Users.Persistence;

internal class UsersRepository(
	ILogger<UsersRepository> logger,
	UserManager<User> userManager,
	ClubClock clock) : IUsersRepository
{
    public async Task<Guid> CreateUser(CreateUserRequest request, CancellationToken cancellationToken)
    {
		cancellationToken.ThrowIfCancellationRequested();

		if (!request.AcceptPrivacyPolicy)
			throw new PrivacyPolicyNotAcceptedException();

		User newUser = User.Create(
			request.FirstName,
			request.LastName,
			request.Street,
			request.StreetNumber,
			request.Unit,
			request.City,
			request.BirthDate,
			request.Gender,
			request.Email,
			request.PhoneNumber,
			clock.Today);
		newUser.AcceptPrivacyPolicy(clock.UtcNow);

		var result = await userManager.CreateAsync(newUser, request.Password);
		if (!result.Succeeded)
		{
			var errors = result.Errors.Select(e => e.Description).ToArray();
			throw new UserCreationFailedException(errors);
		}

		logger.LogUserCreated(newUser.Id);
		return newUser.Id;
    }

	public async Task<UserDto> GetUserById(Guid userId, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();

		var user = await FindActiveUser(userId);
		return user.ToDto();
	}

	public async Task<UserDto> UpdateProfile(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();

		var user = await FindActiveUser(userId);
		user.SetFirstName(request.FirstName);
		user.SetLastName(request.LastName);
		user.SetStreet(request.Street);
		user.SetStreetNumber(request.StreetNumber);
		user.SetUnit(request.Unit);
		user.SetCity(request.City);
		user.SetBirthDate(request.BirthDate, clock.Today);
		user.SetGender(request.Gender);
		user.SetPhoneNumber(request.PhoneNumber);

		var result = await userManager.UpdateAsync(user);
		if (!result.Succeeded)
		{
			var errors = result.Errors.Select(e => e.Description).ToArray();
			throw new UserUpdateFailedException(errors);
		}

		logger.LogUserProfileUpdated(user.Id);
		return user.ToDto();
	}

	public async Task<UserDto> SetWhatsAppConsent(Guid userId, bool consent, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();

		var user = await FindActiveUser(userId);
		user.SetWhatsAppConsent(consent, clock.UtcNow);

		var result = await userManager.UpdateAsync(user);
		if (!result.Succeeded)
		{
			var errors = result.Errors.Select(e => e.Description).ToArray();
			throw new UserUpdateFailedException(errors);
		}

		logger.LogWhatsAppConsentChanged(user.Id, consent);
		return user.ToDto();
	}

	private async Task<User> FindActiveUser(Guid userId)
	{
		var user = await userManager.FindByIdAsync(userId.ToString());
		if (user is null || user.DeletedAt is not null)
			throw new UserNotFoundException(userId);

		return user;
	}
}
