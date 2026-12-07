using Microsoft.EntityFrameworkCore;
using ParqueSur.Members.Contracts.Directory;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Time;

namespace ParqueSur.Members.Persistence;

/// <summary>Consultas de solo lectura sobre socios y entrenadores para otros módulos (sin tracking).</summary>
internal class MembersDirectory(MembersDbContext dbContext, ClubClock clock) : IMembersDirectory
{
	public async Task<CoachRole?> GetCurrentCoachRole(Guid userId, Guid categoryId, CancellationToken cancellationToken)
	{
		var roles = await CurrentAssignments(userId)
			.Where(c => c.CategoryId == categoryId)
			.Select(c => c.Role)
			.ToListAsync(cancellationToken);
		// Si tuviera los dos roles (no debería), el de principal
		return roles.Count == 0 ? null : roles.Min();
	}

	public async Task<IReadOnlyList<Guid>> GetCurrentCoachCategoryIds(Guid userId, CancellationToken cancellationToken) =>
		await CurrentAssignments(userId)
			.Select(c => c.CategoryId)
			.Distinct()
			.ToListAsync(cancellationToken);

	public async Task<IReadOnlyList<Guid>> GetActivePlayerMemberIds(Guid categoryId, CancellationToken cancellationToken) =>
		await dbContext.Enrollments
			.AsNoTracking()
			.Where(e => e.CategoryId == categoryId && e.Status == EnrollmentStatus.Active)
			.Select(e => e.MemberId)
			.Distinct()
			.ToListAsync(cancellationToken);

	public async Task<IReadOnlyList<Guid>> GetManagedMemberIds(Guid userId, CancellationToken cancellationToken)
	{
		var livingMemberships = dbContext.Memberships
			.Where(ms => ms.Status == MembershipStatus.Pending
				|| ms.Status == MembershipStatus.Active
				|| ms.Status == MembershipStatus.Suspended);
		var living = livingMemberships
			.SelectMany(ms => ms.Members)
			.Where(m => m.Status == MemberStatus.Pending || m.Status == MemberStatus.Active);

		// Él mismo y, si es titular, todo su grupo
		var heldMembershipIds = living.Where(m => m.UserId == userId && m.IsHolder).Select(m => m.MembershipId);
		return await living
			.Where(m => m.UserId == userId || heldMembershipIds.Contains(m.MembershipId))
			.Select(m => m.Id)
			.ToListAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<MemberCategoryDto>> GetActiveCategories(IEnumerable<Guid> memberIds, CancellationToken cancellationToken)
	{
		var ids = memberIds.Distinct().ToArray();
		if (ids.Length == 0)
			return [];

		return await dbContext.Enrollments
			.AsNoTracking()
			.Where(e => ids.Contains(e.MemberId) && e.Status == EnrollmentStatus.Active)
			.Select(e => new MemberCategoryDto(e.MemberId, e.CategoryId))
			.ToListAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<MemberInfoDto>> GetMembers(IEnumerable<Guid> memberIds, CancellationToken cancellationToken)
	{
		var ids = memberIds.Distinct().ToArray();
		if (ids.Length == 0)
			return [];

		return await dbContext.Members
			.AsNoTracking()
			.Where(m => ids.Contains(m.Id))
			.Select(m => new MemberInfoDto(
				m.Id,
				m.UserId,
				dbContext.Members
					.Where(h => h.MembershipId == m.MembershipId && h.IsHolder)
					.Select(h => h.UserId)
					.FirstOrDefault(),
				m.FirstName,
				m.LastName,
				m.BirthDate,
				m.Gender))
			.ToListAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<Guid>> GetCurrentCommitteeSportIds(Guid userId, CancellationToken cancellationToken) =>
		await CurrentCommitteeAssignments(dbContext, userId, clock.Today)
			.Select(c => c.SportId)
			.Distinct()
			.ToListAsync(cancellationToken);

	/// <summary>Asignaciones vigentes hoy del usuario, siempre que siga siendo miembro activo de una afiliación activa.</summary>
	private IQueryable<Domain.Entities.CoachAssignment> CurrentAssignments(Guid userId)
	{
		var today = clock.Today;
		var memberIds = ActiveMemberIds(dbContext, userId);
		return dbContext.CoachAssignments
			.AsNoTracking()
			.Where(c => memberIds.Contains(c.MemberId) && c.From <= today && (c.To == null || c.To >= today));
	}

	/// <summary>
	/// Subcomisiones que el usuario integra <paramref name="today"/>, siempre que siga siendo miembro activo de una
	/// afiliación activa (todo el personal debe ser socio). Lo usa también <see cref="CommitteesRepository"/>.
	/// </summary>
	internal static IQueryable<Domain.Entities.SportCommitteeAssignment> CurrentCommitteeAssignments(
		MembersDbContext dbContext, Guid userId, DateOnly today)
	{
		var memberIds = ActiveMemberIds(dbContext, userId);
		return dbContext.SportCommitteeAssignments
			.AsNoTracking()
			.Where(c => memberIds.Contains(c.MemberId) && c.From <= today && (c.To == null || c.To >= today));
	}

	private static IQueryable<Guid> ActiveMemberIds(MembersDbContext dbContext, Guid userId) =>
		dbContext.Memberships
			.Where(ms => ms.Status == MembershipStatus.Active)
			.SelectMany(ms => ms.Members)
			.Where(m => m.UserId == userId && m.Status == MemberStatus.Active)
			.Select(m => m.Id);
}
