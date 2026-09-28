using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Contracts.Repositories;
using ParqueSur.Members.Domain.Entities;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Members.Persistence.Exceptions;
using ParqueSur.Members.Persistence.Extensions;
using ParqueSur.Shared.Time;

namespace ParqueSur.Members.Persistence;

internal class CoachesRepository(ILogger<CoachesRepository> logger, MembersDbContext dbContext, ClubClock clock) : ICoachesRepository
{
	public async Task<IReadOnlyList<CoachAssignmentDataDto>> GetAssignments(
		Guid? sportId, bool includeEnded, CancellationToken cancellationToken)
	{
		var today = clock.Today;
		var query = dbContext.CoachAssignments.AsNoTracking();
		if (sportId is not null)
			query = query.Where(c => c.SportId == sportId);
		if (!includeEnded)
			query = query.Where(c => c.To == null || c.To >= today);

		return await ToData(query).ToListAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<CoachAssignmentDataDto>> GetCurrentAssignmentsOfUser(Guid userId, CancellationToken cancellationToken)
	{
		// Todo el personal debe ser socio: si dejó de serlo, sus asignaciones no cuentan (aunque no se hayan terminado)
		var today = clock.Today;
		var memberIds = dbContext.Memberships
			.Where(ms => ms.Status == MembershipStatus.Active)
			.SelectMany(ms => ms.Members)
			.Where(m => m.UserId == userId && m.Status == MemberStatus.Active)
			.Select(m => m.Id);

		return await ToData(dbContext.CoachAssignments
				.AsNoTracking()
				.Where(c => memberIds.Contains(c.MemberId) && c.From <= today && (c.To == null || c.To >= today)))
			.ToListAsync(cancellationToken);
	}

	public async Task<CoachAssignmentDataDto> Assign(
		Guid userId, Guid sportId, Guid categoryId, CoachRole role, DateOnly from, CancellationToken cancellationToken)
	{
		// Todo el personal debe ser socio: miembro activo de una afiliación activa
		var memberId = await dbContext.Memberships
			.Where(ms => ms.Status == MembershipStatus.Active)
			.SelectMany(ms => ms.Members)
			.Where(m => m.UserId == userId && m.Status == MemberStatus.Active)
			.Select(m => (Guid?)m.Id)
			.FirstOrDefaultAsync(cancellationToken)
			?? throw new CoachNotActiveMemberException(userId);

		var today = clock.Today;
		var alreadyAssigned = await dbContext.CoachAssignments.AnyAsync(
			c => c.MemberId == memberId && c.CategoryId == categoryId && (c.To == null || c.To >= today),
			cancellationToken);
		if (alreadyAssigned)
			throw new CoachAlreadyAssignedException(categoryId);

		var assignment = CoachAssignment.Create(memberId, sportId, categoryId, role, from);
		dbContext.CoachAssignments.Add(assignment);
		await dbContext.SaveChangesChecked(cancellationToken);

		logger.LogCoachAssigned(assignment.Id, memberId, categoryId);
		return new CoachAssignmentDataDto(
			assignment.Id, memberId, userId, sportId, categoryId, assignment.Role, assignment.From, assignment.To);
	}

	public async Task<CoachAssignmentDataDto> End(Guid assignmentId, CancellationToken cancellationToken)
	{
		var assignment = await dbContext.CoachAssignments.SingleOrDefaultAsync(c => c.Id == assignmentId, cancellationToken)
			?? throw new CoachAssignmentNotFoundException(assignmentId);
		var userId = await dbContext.Members
			.Where(m => m.Id == assignment.MemberId)
			.Select(m => m.UserId!.Value)
			.SingleAsync(cancellationToken);

		// Lo que no llegó a empezar (o empieza hoy) no deja historial: se borra
		var today = clock.Today;
		if (!assignment.HasStartedOn(today.AddDays(-1)))
			dbContext.CoachAssignments.Remove(assignment);
		else
			assignment.End(today);

		await dbContext.SaveChangesChecked(cancellationToken);
		logger.LogCoachAssignmentEnded(assignmentId);
		return new CoachAssignmentDataDto(
			assignment.Id, assignment.MemberId, userId, assignment.SportId, assignment.CategoryId, assignment.Role, assignment.From, assignment.To);
	}

	private IQueryable<CoachAssignmentDataDto> ToData(IQueryable<CoachAssignment> assignments) =>
		assignments.Join(
			dbContext.Members,
			c => c.MemberId,
			m => m.Id,
			(c, m) => new CoachAssignmentDataDto(c.Id, c.MemberId, m.UserId!.Value, c.SportId, c.CategoryId, c.Role, c.From, c.To));
}
