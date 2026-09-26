using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Contracts.Repositories;
using ParqueSur.Members.Domain.Entities;
using ParqueSur.Members.Persistence.Exceptions;
using ParqueSur.Members.Persistence.Extensions;
using ParqueSur.Members.Persistence.Mappings;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Pagination;

namespace ParqueSur.Members.Persistence;

internal class MembershipsRepository(
	ILogger<MembershipsRepository> logger,
	MembersDbContext dbContext) : IMembershipsRepository
{
	private const int MaxPageSize = 100;
	private const string NextMemberNumberSql =
		"SELECT NEXT VALUE FOR [" + DependencyInjection.Schema + "].[" + MembersDbContext.MemberNumberSequence + "] AS [Value]";

	private static readonly MemberStatus[] LivingMemberStatuses = [MemberStatus.Pending, MemberStatus.Active];

	public async Task<MembershipDto> GetMembership(Guid membershipId, CancellationToken cancellationToken)
	{
		var membership = await FindMembership(membershipId, cancellationToken);
		return await ToDto(membership, cancellationToken);
	}

	public async Task<MembershipDto?> GetCurrentMembershipOfUser(Guid userId, CancellationToken cancellationToken)
	{
		var membershipId = await dbContext.Members
			.Where(m => m.UserId == userId && LivingMemberStatuses.Contains(m.Status))
			.Select(m => (Guid?)m.MembershipId)
			.FirstOrDefaultAsync(cancellationToken);

		// Sin afiliación viva: la última en la que fue titular (para mostrar, p. ej., el motivo de un rechazo)
		membershipId ??= await dbContext.Memberships
			.Where(ms => ms.Members.Any(m => m.IsHolder && m.UserId == userId))
			.OrderByDescending(ms => ms.RequestedAt)
			.Select(ms => (Guid?)ms.Id)
			.FirstOrDefaultAsync(cancellationToken);

		return membershipId is null ? null : await GetMembership(membershipId.Value, cancellationToken);
	}

	public async Task<MembershipStatsDto> GetStats(CancellationToken cancellationToken)
	{
		var activeMemberships = dbContext.Memberships.AsNoTracking().Where(ms => ms.Status == MembershipStatus.Active);

		var membershipCount = await activeMemberships.CountAsync(cancellationToken);
		var memberCount = await activeMemberships
			.SelectMany(ms => ms.Members)
			.CountAsync(m => m.Status == MemberStatus.Active, cancellationToken);
		var pendingMemberCount = await activeMemberships
			.SelectMany(ms => ms.Members)
			.CountAsync(m => m.Status == MemberStatus.Pending, cancellationToken);

		var suspendedCount = await dbContext.Memberships.CountAsync(ms => ms.Status == MembershipStatus.Suspended, cancellationToken);
		var pendingMembershipCount = await dbContext.Memberships.CountAsync(ms => ms.Status == MembershipStatus.Pending, cancellationToken);
		var pendingEnrollmentCount = await dbContext.Enrollments.CountAsync(e => e.Status == EnrollmentStatus.Pending, cancellationToken);

		return new MembershipStatsDto(
			memberCount, membershipCount, suspendedCount, pendingMembershipCount, pendingMemberCount, pendingEnrollmentCount);
	}

	public async Task<PagedResult<MembershipSummaryDto>> SearchMemberships(
		MembershipStatus? status,
		bool pendingMembers,
		IReadOnlyCollection<Guid>? userIds,
		string? search,
		int page,
		int pageSize,
		CancellationToken cancellationToken)
	{
		page = Math.Max(page, 1);
		pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

		var query = dbContext.Memberships.AsNoTracking();
		if (status is not null)
			query = query.Where(ms => ms.Status == status);
		if (pendingMembers)
			query = query.Where(ms => ms.Members.Any(m => m.Status == MemberStatus.Pending));

		search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
		if (search is not null)
		{
			var ids = userIds?.ToArray() ?? [];
			query = query.Where(ms => ms.Members.Any(m =>
				(m.UserId != null && ids.Contains(m.UserId.Value))
				|| m.FirstName!.Contains(search)
				|| m.LastName!.Contains(search)));
		}

		var total = await query.CountAsync(cancellationToken);
		var rows = await query
			.OrderByDescending(ms => ms.RequestedAt)
			.Skip((page - 1) * pageSize)
			.Take(pageSize)
			.Select(ms => new
			{
				ms.Id,
				ms.Status,
				ms.PlanId,
				ms.RequestedAt,
				HolderUserId = ms.Members.Where(m => m.IsHolder).Select(m => m.UserId!.Value).First(),
				MemberCount = ms.Members.Count(m => LivingMemberStatuses.Contains(m.Status)),
				PendingMemberCount = ms.Members.Count(m => m.Status == MemberStatus.Pending),
				PendingEnrollmentCount = ms.Members.SelectMany(m => m.Enrollments).Count(e => e.Status == EnrollmentStatus.Pending),
			})
			.ToListAsync(cancellationToken);

		var planIds = rows.Select(r => r.PlanId).Distinct().ToArray();
		var plans = await dbContext.Plans
			.AsNoTracking()
			.Where(p => planIds.Contains(p.Id))
			.ToDictionaryAsync(p => p.Id, cancellationToken);

		// Nombre y email del titular: los completa el servicio desde Users
		var items = rows
			.Select(r => new MembershipSummaryDto(
				r.Id,
				r.Status,
				plans[r.PlanId].Name,
				plans[r.PlanId].Kind,
				r.HolderUserId,
				string.Empty,
				string.Empty,
				r.MemberCount,
				r.PendingMemberCount,
				r.PendingEnrollmentCount,
				r.RequestedAt))
			.ToList();

		return new PagedResult<MembershipSummaryDto>(items, total, page, pageSize);
	}

	public async Task<MembershipDto> CreateMembership(
		Guid planId,
		Guid holderUserId,
		DateOnly holderBirthDate,
		Guid requestedByUserId,
		Guid? approvedByUserId,
		CancellationToken cancellationToken)
	{
		var plan = await FindPlan(planId, cancellationToken);
		// Los planes no públicos solo los asigna un Admin
		if (!plan.IsActive || (approvedByUserId is null && !plan.IsPublic))
			throw new PlanNotAvailableException(planId);
		await EnsureNoLivingMembership(holderUserId, cancellationToken);

		var today = MembersClock.Today;
		var membership = approvedByUserId is { } adminUserId
			? Membership.CreateApproved(plan.Id, plan.Kind, holderUserId, holderBirthDate, adminUserId, today)
			: Membership.Request(plan.Id, plan.Kind, holderUserId, holderBirthDate, requestedByUserId, today);

		dbContext.Memberships.Add(membership);
		await AssignMemberNumbers(membership, cancellationToken);
		await dbContext.SaveChangesChecked(cancellationToken);

		logger.LogMembershipCreated(membership.Id, membership.Status);
		return membership.ToDto(plan, today);
	}

	public async Task<MembershipDto> Approve(
		Guid membershipId, Guid adminUserId, Guid? newPlanId, DateOnly holderBirthDate, CancellationToken cancellationToken)
	{
		var membership = await FindMembership(membershipId, cancellationToken);
		if (newPlanId is { } planId && planId != membership.PlanId)
		{
			var plan = await FindPlan(planId, cancellationToken);
			if (!plan.IsActive)
				throw new PlanNotAvailableException(planId);
			membership.ChangePlan(plan.Id, plan.Kind, holderBirthDate, MembersClock.Today);
		}
		membership.Approve(adminUserId);

		return await SaveStatusChange(membership, cancellationToken);
	}

	public Task<MembershipDto> Reject(Guid membershipId, Guid adminUserId, string reason, CancellationToken cancellationToken) =>
		ChangeStatus(membershipId, m => m.Reject(adminUserId, reason), cancellationToken);

	public Task<MembershipDto> Withdraw(Guid membershipId, CancellationToken cancellationToken) =>
		ChangeStatus(membershipId, m => m.Withdraw(), cancellationToken);

	public Task<MembershipDto> Suspend(Guid membershipId, CancellationToken cancellationToken) =>
		ChangeStatus(membershipId, m => m.Suspend(), cancellationToken);

	public Task<MembershipDto> Reactivate(Guid membershipId, CancellationToken cancellationToken) =>
		ChangeStatus(membershipId, m => m.Reactivate(), cancellationToken);

	public Task<MembershipDto> Cancel(Guid membershipId, CancellationToken cancellationToken) =>
		ChangeStatus(membershipId, m => m.Cancel(), cancellationToken);

	public async Task<MembershipDto> AddMemberWithAccount(Guid membershipId, Guid userId, bool addedByAdmin, CancellationToken cancellationToken)
	{
		var membership = await FindMembership(membershipId, cancellationToken);
		var plan = await FindPlan(membership.PlanId, cancellationToken);
		// Primero la regla del grupo (p. ej. "ya es miembro de esta afiliación") y después la global
		if (!membership.Members.Any(m => m.IsLiving && m.UserId == userId))
			await EnsureNoLivingMembership(userId, cancellationToken);

		var member = membership.AddMemberWithAccount(userId, plan.Kind, addedByAdmin);
		return await SaveMemberChange(membership, member, cancellationToken);
	}

	public async Task<MembershipDto> AddMinor(Guid membershipId, AddMinorRequest request, bool addedByAdmin, CancellationToken cancellationToken)
	{
		var membership = await FindMembership(membershipId, cancellationToken);
		var plan = await FindPlan(membership.PlanId, cancellationToken);

		var member = membership.AddMinor(
			request.FirstName, request.LastName, request.BirthDate, request.Gender, plan.Kind, addedByAdmin, MembersClock.Today);
		return await SaveMemberChange(membership, member, cancellationToken);
	}

	public Task<MembershipDto> ApproveMember(Guid membershipId, Guid memberId, CancellationToken cancellationToken) =>
		ChangeMember(membershipId, memberId, (membership, member) => membership.ApproveMember(member), cancellationToken);

	public Task<MembershipDto> RejectMember(Guid membershipId, Guid memberId, CancellationToken cancellationToken) =>
		ChangeMember(membershipId, memberId, (membership, member) => membership.RejectMember(member), cancellationToken);

	public Task<MembershipDto> RemoveMember(Guid membershipId, Guid memberId, CancellationToken cancellationToken) =>
		ChangeMember(membershipId, memberId, (membership, member) => membership.RemoveMember(member), cancellationToken);

	// --- Inscripciones a deportes ----------------------------------------------------------------

	public async Task<MembershipDto> Enroll(
		Guid membershipId,
		Guid memberId,
		EnrollmentCategoryDto category,
		Gender gender,
		int sportAge,
		Guid requestedByUserId,
		Guid? approvedByUserId,
		CancellationToken cancellationToken)
	{
		var membership = await FindMembership(membershipId, cancellationToken);
		var member = membership.FindMember(memberId) ?? throw new MemberNotFoundException(memberId);
		var enrollment = membership.Enroll(member, category, gender, sportAge, requestedByUserId, approvedByUserId);
		return await SaveEnrollmentChange(membership, enrollment, cancellationToken);
	}

	public Task<MembershipDto> ApproveEnrollment(Guid membershipId, Guid enrollmentId, Guid adminUserId, CancellationToken cancellationToken) =>
		ChangeEnrollment(membershipId, enrollmentId, (membership, _, enrollment) => membership.ApproveEnrollment(enrollment, adminUserId), cancellationToken);

	public Task<MembershipDto> RejectEnrollment(
		Guid membershipId, Guid enrollmentId, Guid adminUserId, string reason, CancellationToken cancellationToken) =>
		ChangeEnrollment(membershipId, enrollmentId, (membership, _, enrollment) => membership.RejectEnrollment(enrollment, adminUserId, reason), cancellationToken);

	public Task<MembershipDto> EndEnrollment(Guid membershipId, Guid enrollmentId, CancellationToken cancellationToken) =>
		ChangeEnrollment(membershipId, enrollmentId, (membership, _, enrollment) => membership.EndEnrollment(enrollment), cancellationToken);

	public Task<MembershipDto> ChangeEnrollmentCategory(
		Guid membershipId, Guid enrollmentId, EnrollmentCategoryDto category, Gender gender, int sportAge, CancellationToken cancellationToken) =>
		ChangeEnrollment(
			membershipId,
			enrollmentId,
			(membership, _, enrollment) => membership.ChangeEnrollmentCategory(enrollment, category, gender, sportAge),
			cancellationToken);

	public async Task<PagedResult<EnrollmentSummaryDto>> SearchEnrollments(
		EnrollmentStatus? status, Guid? sportId, int page, int pageSize, CancellationToken cancellationToken)
	{
		page = Math.Max(page, 1);
		pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

		var query =
			from e in dbContext.Enrollments.AsNoTracking()
			join m in dbContext.Members on e.MemberId equals m.Id
			select new { Enrollment = e, Member = m };
		if (status is not null)
			query = query.Where(x => x.Enrollment.Status == status);
		if (sportId is not null)
			query = query.Where(x => x.Enrollment.SportId == sportId);

		var total = await query.CountAsync(cancellationToken);
		// Nombres de los socios con cuenta, deportes y categorías: los completa el servicio
		var items = await query
			.OrderByDescending(x => x.Enrollment.RequestedAt)
			.Skip((page - 1) * pageSize)
			.Take(pageSize)
			.Select(x => new EnrollmentSummaryDto(
				x.Enrollment.Id,
				x.Member.MembershipId,
				x.Member.Id,
				x.Member.UserId,
				x.Member.MemberNumber,
				x.Member.UserId == null ? x.Member.FirstName + " " + x.Member.LastName : string.Empty,
				x.Enrollment.SportId,
				string.Empty,
				x.Enrollment.CategoryId,
				string.Empty,
				x.Enrollment.Status,
				x.Enrollment.RequestedAt))
			.ToListAsync(cancellationToken);

		return new PagedResult<EnrollmentSummaryDto>(items, total, page, pageSize);
	}

	public async Task<IReadOnlyList<CategoryEnrollmentCountDto>> GetEnrollmentCounts(Guid sportId, CancellationToken cancellationToken) =>
		await dbContext.Enrollments
			.AsNoTracking()
			.Where(e => e.SportId == sportId && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Pending))
			.GroupBy(e => e.CategoryId)
			.Select(g => new CategoryEnrollmentCountDto(
				g.Key,
				g.Count(e => e.Status == EnrollmentStatus.Active),
				g.Count(e => e.Status == EnrollmentStatus.Pending)))
			.ToListAsync(cancellationToken);

	private async Task<MembershipDto> ChangeEnrollment(
		Guid membershipId, Guid enrollmentId, Action<Membership, Member, SportEnrollment> change, CancellationToken cancellationToken)
	{
		var membership = await FindMembership(membershipId, cancellationToken);
		var (member, enrollment) = membership.FindEnrollment(enrollmentId) ?? throw new EnrollmentNotFoundException(enrollmentId);
		change(membership, member, enrollment);
		return await SaveEnrollmentChange(membership, enrollment, cancellationToken);
	}

	private async Task<MembershipDto> SaveEnrollmentChange(Membership membership, SportEnrollment enrollment, CancellationToken cancellationToken)
	{
		await dbContext.SaveChangesChecked(cancellationToken);

		logger.LogEnrollmentStatusChanged(enrollment.Id, membership.Id, enrollment.Status);
		return await ToDto(membership, cancellationToken);
	}

	private async Task<MembershipDto> ChangeStatus(Guid membershipId, Action<Membership> change, CancellationToken cancellationToken)
	{
		var membership = await FindMembership(membershipId, cancellationToken);
		change(membership);
		return await SaveStatusChange(membership, cancellationToken);
	}

	private async Task<MembershipDto> ChangeMember(
		Guid membershipId, Guid memberId, Action<Membership, Member> change, CancellationToken cancellationToken)
	{
		var membership = await FindMembership(membershipId, cancellationToken);
		var member = membership.FindMember(memberId) ?? throw new MemberNotFoundException(memberId);
		change(membership, member);
		return await SaveMemberChange(membership, member, cancellationToken);
	}

	private async Task<MembershipDto> SaveStatusChange(Membership membership, CancellationToken cancellationToken)
	{
		await AssignMemberNumbers(membership, cancellationToken);
		await dbContext.SaveChangesChecked(cancellationToken);

		logger.LogMembershipStatusChanged(membership.Id, membership.Status);
		return await ToDto(membership, cancellationToken);
	}

	private async Task<MembershipDto> SaveMemberChange(Membership membership, Member member, CancellationToken cancellationToken)
	{
		await AssignMemberNumbers(membership, cancellationToken);
		await dbContext.SaveChangesChecked(cancellationToken);

		logger.LogMemberStatusChanged(member.Id, membership.Id, member.Status);
		return await ToDto(membership, cancellationToken);
	}

	/// <summary>
	/// Da número de socio (de la secuencia de SQL Server) a los miembros aprobados que aún no tienen:
	/// titular primero y el resto por fecha de alta.
	/// </summary>
	private async Task AssignMemberNumbers(Membership membership, CancellationToken cancellationToken)
	{
		var unnumbered = membership.Members
			.Where(m => m.Status == MemberStatus.Active && m.MemberNumber is null)
			.OrderByDescending(m => m.IsHolder)
			.ThenBy(m => m.JoinedAt);
		foreach (var member in unnumbered)
		{
			// ToListAsync y no SingleAsync: los operadores LINQ envuelven el SQL en una subconsulta,
			// y SQL Server no admite NEXT VALUE FOR dentro de una (error 11719)
			var numbers = await dbContext.Database
				.SqlQueryRaw<long>(NextMemberNumberSql)
				.ToListAsync(cancellationToken);
			member.AssignNumber(numbers.Single());
		}
	}

	private async Task EnsureNoLivingMembership(Guid userId, CancellationToken cancellationToken)
	{
		// Los miembros vivos (Pending/Active) solo existen en afiliaciones vivas: al terminar pasan a Ended
		if (await dbContext.Members.AnyAsync(m => m.UserId == userId && LivingMemberStatuses.Contains(m.Status), cancellationToken))
			throw new UserAlreadyMemberException(userId);
	}

	private async Task<Membership> FindMembership(Guid membershipId, CancellationToken cancellationToken) =>
		await dbContext.Memberships
			.Include(ms => ms.Members)
			.ThenInclude(m => m.Enrollments)
			.AsSplitQuery()
			.SingleOrDefaultAsync(ms => ms.Id == membershipId, cancellationToken)
			?? throw new MembershipNotFoundException(membershipId);

	private async Task<MembershipPlan> FindPlan(Guid planId, CancellationToken cancellationToken) =>
		await dbContext.Plans
			.Include(p => p.Fees)
			.SingleOrDefaultAsync(p => p.Id == planId, cancellationToken)
			?? throw new PlanNotFoundException(planId);

	private async Task<MembershipDto> ToDto(Membership membership, CancellationToken cancellationToken)
	{
		var plan = await FindPlan(membership.PlanId, cancellationToken);
		return membership.ToDto(plan, MembersClock.Today);
	}
}
