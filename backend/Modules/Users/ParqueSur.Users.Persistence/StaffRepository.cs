using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ParqueSur.Users.Contracts.Authorization;
using ParqueSur.Users.Contracts.Dtos;
using ParqueSur.Users.Contracts.Repositories;
using ParqueSur.Users.Domain.Entities;
using ParqueSur.Users.Persistence.Exceptions;
using ParqueSur.Users.Persistence.Extensions;

namespace ParqueSur.Users.Persistence;

/// <summary>Roles del personal. Las escrituras van por <see cref="UserManager{TUser}"/>; el listado, por el DbContext.</summary>
internal class StaffRepository(
	ILogger<StaffRepository> logger,
	UsersDbContext dbContext,
	UserManager<User> userManager) : IStaffRepository
{
	public async Task<IReadOnlyList<StaffMemberDto>> GetStaff(CancellationToken cancellationToken)
	{
		var rows = await (
				from userRole in dbContext.UserRoles
				join role in dbContext.Roles on userRole.RoleId equals role.Id
				join user in dbContext.Users on userRole.UserId equals user.Id
				where user.DeletedAt == null
				select new { user.Id, user.FirstName, user.LastName, user.Email, Role = role.Name })
			.AsNoTracking()
			.ToListAsync(cancellationToken);

		return
		[
			.. rows
				.GroupBy(r => r.Id)
				.Select(g =>
				{
					var first = g.First();
					return new StaffMemberDto(first.Id, first.FirstName, first.LastName, first.Email!, SortRoles(g.Select(r => r.Role!)));
				})
				.OrderBy(s => s.LastName, StringComparer.CurrentCultureIgnoreCase)
				.ThenBy(s => s.FirstName, StringComparer.CurrentCultureIgnoreCase),
		];
	}

	public async Task<StaffMemberDto> AssignRole(string email, string role, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();

		var roleName = KnownRole(role);
		var user = await userManager.FindByEmailAsync(email.Trim());
		if (user is null || user.DeletedAt is not null)
			throw new StaffUserNotFoundException(email.Trim());

		if (await userManager.IsInRoleAsync(user, roleName))
			throw new StaffRoleAlreadyAssignedException(roleName);

		var result = await userManager.AddToRoleAsync(user, roleName);
		if (!result.Succeeded)
			throw new StaffRoleChangeFailedException([.. result.Errors.Select(e => e.Description)]);

		logger.LogStaffRoleAssigned(user.Id, roleName);
		var roles = await userManager.GetRolesAsync(user);
		return new StaffMemberDto(user.Id, user.FirstName, user.LastName, user.Email!, SortRoles(roles));
	}

	public async Task RemoveRole(Guid actorUserId, Guid userId, string role, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();

		var roleName = KnownRole(role);
		if (userId == actorUserId && roleName == Roles.Admin)
			throw new CannotRemoveOwnAdminException(userId);

		var user = await userManager.FindByIdAsync(userId.ToString());
		if (user is null || user.DeletedAt is not null)
			throw new StaffUserNotFoundException(userId.ToString());

		if (!await userManager.IsInRoleAsync(user, roleName))
			throw new StaffRoleNotAssignedException(roleName);

		var result = await userManager.RemoveFromRoleAsync(user, roleName);
		if (!result.Succeeded)
			throw new StaffRoleChangeFailedException([.. result.Errors.Select(e => e.Description)]);

		logger.LogStaffRoleRemoved(user.Id, roleName);
	}

	/// <summary>El nombre canónico del rol (sin distinguir mayúsculas), o <see cref="StaffRoleUnknownException"/>.</summary>
	private static string KnownRole(string role) =>
		Roles.All.FirstOrDefault(r => string.Equals(r, role?.Trim(), StringComparison.OrdinalIgnoreCase))
			?? throw new StaffRoleUnknownException(role ?? string.Empty);

	/// <summary>En el orden de <see cref="Roles.All"/> (Admin primero).</summary>
	private static IReadOnlyList<string> SortRoles(IEnumerable<string> roles) =>
		[.. roles.Distinct().OrderBy(RoleOrder).ThenBy(r => r, StringComparer.Ordinal)];

	private static int RoleOrder(string role)
	{
		for (var i = 0; i < Roles.All.Count; i++)
			if (Roles.All[i] == role)
				return i;
		return int.MaxValue;
	}
}
