using Microsoft.EntityFrameworkCore;
using ParqueSur.Users.Contracts.Directory;
using ParqueSur.Users.Domain.Entities;

namespace ParqueSur.Users.Persistence;

/// <summary>Consultas de solo lectura sobre usuarios no borrados (sin tracking; las escrituras van por UserManager).</summary>
internal class UserDirectory(UsersDbContext dbContext) : IUserDirectory
{
	public async Task<UserSummaryDto?> FindByEmail(string email, CancellationToken cancellationToken)
	{
		var normalizedEmail = email.Trim().ToUpperInvariant();
		return await ActiveUsers()
			.Where(u => u.NormalizedEmail == normalizedEmail)
			.Select(ToSummary)
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<UserSummaryDto?> GetById(Guid userId, CancellationToken cancellationToken) =>
		await ActiveUsers()
			.Where(u => u.Id == userId)
			.Select(ToSummary)
			.SingleOrDefaultAsync(cancellationToken);

	public async Task<IReadOnlyList<UserSummaryDto>> GetByIds(IEnumerable<Guid> userIds, CancellationToken cancellationToken)
	{
		var ids = userIds.Distinct().ToArray();
		if (ids.Length == 0)
			return [];

		return await ActiveUsers()
			.Where(u => ids.Contains(u.Id))
			.Select(ToSummary)
			.ToListAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<Guid>> SearchIds(string text, int limit, CancellationToken cancellationToken)
	{
		text = text.Trim();
		if (text.Length == 0)
			return [];

		return await ActiveUsers()
			.Where(u => u.FirstName.Contains(text) || u.LastName.Contains(text) || u.Email!.Contains(text))
			.OrderBy(u => u.LastName)
			.Select(u => u.Id)
			.Take(limit)
			.ToListAsync(cancellationToken);
	}

	private IQueryable<User> ActiveUsers() => dbContext.Users
		.AsNoTracking()
		.Where(u => u.DeletedAt == null);

	private static readonly System.Linq.Expressions.Expression<Func<User, UserSummaryDto>> ToSummary = u =>
		new UserSummaryDto(u.Id, u.FirstName, u.LastName, u.Email!, u.BirthDate, u.Gender, u.PhoneNumber, u.WhatsAppConsentAt != null);
}
