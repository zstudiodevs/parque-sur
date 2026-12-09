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

/// <summary>Subcomisiones: mismas reglas que las asignaciones de entrenadores, pero por deporte.</summary>
internal class CommitteesRepository(ILogger<CommitteesRepository> logger, MembersDbContext dbContext, ClubClock clock)
	: ICommitteesRepository
{
	public async Task<IReadOnlyList<CommitteeAssignmentDataDto>> GetAssignments(
		Guid? sportId, bool includeEnded, CancellationToken cancellationToken)
	{
		var today = clock.Today;
		var query = dbContext.SportCommitteeAssignments.AsNoTracking();
		if (sportId is not null)
			query = query.Where(c => c.SportId == sportId);
		if (!includeEnded)
			query = query.Where(c => c.To == null || c.To >= today);

		return await ToData(query).ToListAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<CommitteeAssignmentDataDto>> GetCurrentAssignmentsOfUser(
		Guid userId, CancellationToken cancellationToken) =>
		await ToData(MembersDirectory.CurrentCommitteeAssignments(dbContext, userId, clock.Today))
			.ToListAsync(cancellationToken);

	public async Task<CommitteeAssignmentDataDto> Assign(Guid userId, Guid sportId, DateOnly from, CancellationToken cancellationToken)
	{
		// Todo el personal debe ser socio: miembro activo de una afiliación activa
		var memberId = await dbContext.Memberships
			.Where(ms => ms.Status == MembershipStatus.Active)
			.SelectMany(ms => ms.Members)
			.Where(m => m.UserId == userId && m.Status == MemberStatus.Active)
			.Select(m => (Guid?)m.Id)
			.FirstOrDefaultAsync(cancellationToken)
			?? throw new CommitteeNotActiveMemberException(userId);

		var today = clock.Today;
		var alreadyAssigned = await dbContext.SportCommitteeAssignments.AnyAsync(
			c => c.MemberId == memberId && c.SportId == sportId && (c.To == null || c.To >= today),
			cancellationToken);
		if (alreadyAssigned)
			throw new CommitteeAlreadyAssignedException(sportId);

		var assignment = SportCommitteeAssignment.Create(memberId, sportId, from);
		dbContext.SportCommitteeAssignments.Add(assignment);
		await dbContext.SaveChangesChecked(cancellationToken);

		logger.LogCommitteeAssigned(assignment.Id, memberId, sportId);
		return new CommitteeAssignmentDataDto(assignment.Id, memberId, userId, sportId, assignment.From, assignment.To);
	}

	public async Task<CommitteeAssignmentDataDto> End(Guid assignmentId, CancellationToken cancellationToken)
	{
		var assignment = await dbContext.SportCommitteeAssignments.SingleOrDefaultAsync(c => c.Id == assignmentId, cancellationToken)
			?? throw new CommitteeAssignmentNotFoundException(assignmentId);
		var userId = await dbContext.Members
			.Where(m => m.Id == assignment.MemberId)
			.Select(m => m.UserId!.Value)
			.SingleAsync(cancellationToken);

		// Lo que no llegó a empezar (o empieza hoy) no deja historial: se borra
		var today = clock.Today;
		if (!assignment.HasStartedOn(today.AddDays(-1)))
			dbContext.SportCommitteeAssignments.Remove(assignment);
		else
			assignment.End(today);

		await dbContext.SaveChangesChecked(cancellationToken);
		logger.LogCommitteeAssignmentEnded(assignmentId);
		return new CommitteeAssignmentDataDto(
			assignment.Id, assignment.MemberId, userId, assignment.SportId, assignment.From, assignment.To);
	}

	private IQueryable<CommitteeAssignmentDataDto> ToData(IQueryable<SportCommitteeAssignment> assignments) =>
		assignments.Join(
			dbContext.Members,
			c => c.MemberId,
			m => m.Id,
			(c, m) => new CommitteeAssignmentDataDto(c.Id, c.MemberId, m.UserId!.Value, c.SportId, c.From, c.To));
}
