using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ParqueSur.Shared.Time;
using ParqueSur.Users.Contracts.Dtos;
using ParqueSur.Users.Contracts.Repositories;
using ParqueSur.Users.Domain.Constants;
using ParqueSur.Users.Domain.Entities;
using ParqueSur.Users.Persistence.Exceptions;
using ParqueSur.Users.Persistence.Extensions;
using ParqueSur.Users.Persistence.Mappings;

namespace ParqueSur.Users.Persistence;

internal class AuthRepository(
	ILogger<AuthRepository> logger,
	UserManager<User> userManager,
	UsersDbContext dbContext,
	ClubClock clock) : IAuthRepository
{
	public async Task<UserDto> ValidateCredentials(LoginRequest request, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();

		var user = await userManager.FindByEmailAsync(request.Email);
		if (user is null || user.DeletedAt is not null)
			throw new InvalidCredentialsException(request.Email);

		// Bloqueada: ni se mira la contraseña (aunque sea la correcta) hasta que venza el bloqueo
		if (await userManager.IsLockedOutAsync(user))
			throw new AccountLockedOutException(request.Email, user.LockoutEnd);

		if (!await userManager.CheckPasswordAsync(user, request.Password))
		{
			await userManager.AccessFailedAsync(user);
			if (await userManager.IsLockedOutAsync(user))
			{
				logger.LogAccountLockedOut(user.Id, user.LockoutEnd);
				throw new AccountLockedOutException(request.Email, user.LockoutEnd);
			}
			throw new InvalidCredentialsException(request.Email);
		}

		if (user.AccessFailedCount > 0)
			await userManager.ResetAccessFailedCountAsync(user);
		user.RegisterLogin(clock.UtcNow);
		await userManager.UpdateAsync(user);

		logger.LogUserLoggedIn(user.Id);
		return user.ToDto();
	}

	public async Task ChangePassword(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();

		var user = await userManager.FindByIdAsync(userId.ToString());
		if (user is null || user.DeletedAt is not null)
			throw new UserNotFoundException(userId);

		var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
		if (!result.Succeeded)
		{
			var errors = result.Errors.Select(e => e.Description).ToArray();
			throw new PasswordChangeFailedException(errors);
		}

		logger.LogPasswordChanged(user.Id);
	}

	public async Task<IReadOnlyList<string>> GetUserRoles(Guid userId, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();

		var user = await userManager.FindByIdAsync(userId.ToString());
		if (user is null || user.DeletedAt is not null)
			throw new UserNotFoundException(userId);

		var roles = await userManager.GetRolesAsync(user);
		return [.. roles];
	}

	public async Task AddRefreshToken(Guid userId, string tokenHash, DateTime expiresAt, CancellationToken cancellationToken)
	{
		dbContext.RefreshTokens.Add(RefreshToken.Create(userId, tokenHash, expiresAt));
		await dbContext.SaveChangesAsync(cancellationToken);
	}

	public async Task<UserDto> RotateRefreshToken(string oldTokenHash, string newTokenHash, DateTime expiresAt, CancellationToken cancellationToken)
	{
		var token = await dbContext.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == oldTokenHash, cancellationToken)
			?? throw new InvalidRefreshTokenException();

		if (token.IsRevoked)
		{
			// Reutilización de un token ya rotado o revocado: posible robo, se cierran todas las sesiones del usuario
			await RevokeAllRefreshTokens(token.UserId, cancellationToken);
			logger.LogRefreshTokenReuseDetected(token.UserId);
			throw new InvalidRefreshTokenException();
		}

		if (!token.IsActiveAt(clock.UtcNow))
			throw new InvalidRefreshTokenException();

		var user = await userManager.FindByIdAsync(token.UserId.ToString());
		token.Revoke(clock.UtcNow);
		if (user is null || user.DeletedAt is not null)
		{
			await dbContext.SaveChangesAsync(cancellationToken);
			throw new InvalidRefreshTokenException();
		}

		dbContext.RefreshTokens.Add(RefreshToken.Create(user.Id, newTokenHash, expiresAt));
		await dbContext.SaveChangesAsync(cancellationToken);

		logger.LogRefreshTokenRotated(user.Id);
		return user.ToDto();
	}

	public async Task RevokeRefreshToken(Guid userId, string tokenHash, CancellationToken cancellationToken)
	{
		var token = await dbContext.RefreshTokens
			.SingleOrDefaultAsync(t => t.TokenHash == tokenHash && t.UserId == userId, cancellationToken);
		if (token is null || token.IsRevoked)
			return;

		token.Revoke(clock.UtcNow);
		await dbContext.SaveChangesAsync(cancellationToken);
		logger.LogRefreshTokensRevoked(1, userId);
	}

	public async Task RevokeAllRefreshTokens(Guid userId, CancellationToken cancellationToken)
	{
		var now = clock.UtcNow;
		var count = await dbContext.RefreshTokens
			.Where(t => t.UserId == userId && t.RevokedAt == null)
			.ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), cancellationToken);

		logger.LogRefreshTokensRevoked(count, userId);
	}

	public async Task<UserDto?> CreatePasswordReset(string email, string tokenHash, DateTime expiresAt, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();

		var user = string.IsNullOrWhiteSpace(email) ? null : await userManager.FindByEmailAsync(email.Trim());
		if (user is null || user.DeletedAt is not null)
			return null;

		var now = clock.UtcNow;
		var recent = now - PasswordResetConstants.MinInterval;
		if (await dbContext.PasswordResetTokens.AnyAsync(t => t.UserId == user.Id && t.CreatedAt > recent, cancellationToken))
		{
			logger.LogPasswordResetThrottled(user.Id, PasswordResetConstants.MinInterval);
			return null;
		}

		dbContext.PasswordResetTokens.Add(PasswordResetToken.Create(user.Id, tokenHash, expiresAt));
		await dbContext.SaveChangesAsync(cancellationToken);

		logger.LogPasswordResetRequested(user.Id);
		return user.ToDto();
	}

	public async Task<Guid> ResetPassword(string tokenHash, string newPassword, CancellationToken cancellationToken)
	{
		var now = clock.UtcNow;
		var token = await dbContext.PasswordResetTokens.SingleOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);
		if (token is null || !token.IsUsableAt(now))
			throw new InvalidPasswordResetTokenException();

		var user = await userManager.FindByIdAsync(token.UserId.ToString());
		if (user is null || user.DeletedAt is not null)
			throw new InvalidPasswordResetTokenException();

		// Se valida antes de quitar la contraseña actual: si la nueva no sirve, el usuario conserva la que tenía y el
		// enlace sigue valiendo para intentar con otra
		var errors = new List<string>();
		foreach (var validator in userManager.PasswordValidators)
		{
			var validation = await validator.ValidateAsync(userManager, user, newPassword);
			errors.AddRange(validation.Errors.Select(e => e.Description));
		}
		if (errors.Count > 0)
			throw new PasswordChangeFailedException(errors);

		var result = await userManager.RemovePasswordAsync(user);
		if (result.Succeeded)
			result = await userManager.AddPasswordAsync(user, newPassword);
		if (!result.Succeeded)
			throw new PasswordChangeFailedException([.. result.Errors.Select(e => e.Description)]);

		// Elegir una contraseña nueva por el enlace del email desbloquea la cuenta
		if (user.LockoutEnd is not null || user.AccessFailedCount > 0)
		{
			await userManager.SetLockoutEndDateAsync(user, null);
			await userManager.ResetAccessFailedCountAsync(user);
		}

		// Este y cualquier otro enlace pendiente del usuario dejan de valer
		await dbContext.PasswordResetTokens
			.Where(t => t.UserId == user.Id && t.UsedAt == null)
			.ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, now), cancellationToken);

		logger.LogPasswordReset(user.Id);
		return user.Id;
	}
}
