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
using ParqueSur.Shared.Infrastructure.Persistence;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.Time;

namespace ParqueSur.Members.Persistence;

internal class MembershipsRepository(
	ILogger<MembershipsRepository> logger,
	MembersDbContext dbContext,
	ClubClock clock) : IMembershipsRepository
{
	private const int MaxPageSize = 100;
	private const string NextMemberNumberSql =
		"SELECT nextval('\"" + DependencyInjection.Schema + "\".\"" + MembersDbContext.MemberNumberSequence + "\"') AS \"Value\"";

	private static readonly MemberStatus[] LivingMemberStatuses = [MemberStatus.Pending, MemberStatus.Active];
	/// <summary>Los miembros que siguen en el grupo o estaban al terminar la afiliación (no los quitados ni los rechazados).</summary>
	private static readonly MemberStatus[] ListedMemberStatuses = [MemberStatus.Pending, MemberStatus.Active, MemberStatus.Ended];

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

	public async Task<IReadOnlyList<Guid>> GetActiveMembershipIds(CancellationToken cancellationToken) =>
		await dbContext.Memberships
			.AsNoTracking()
			.Where(ms => ms.Status == MembershipStatus.Active)
			.OrderBy(ms => ms.RequestedAt)
			.Select(ms => ms.Id)
			.ToListAsync(cancellationToken);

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

		// Lo que el Admin puede revisar: solo se aprueban miembros e inscripciones de afiliaciones activas
		var pendingEnrollmentCount = await activeMemberships
			.SelectMany(ms => ms.Members)
			.SelectMany(m => m.Enrollments)
			.CountAsync(e => e.Status == EnrollmentStatus.Pending, cancellationToken);

		var suspendedCount = await dbContext.Memberships.CountAsync(ms => ms.Status == MembershipStatus.Suspended, cancellationToken);
		var pendingMembershipCount = await dbContext.Memberships.CountAsync(ms => ms.Status == MembershipStatus.Pending, cancellationToken);

		return new MembershipStatsDto(
			memberCount, membershipCount, suspendedCount, pendingMembershipCount, pendingMemberCount, pendingEnrollmentCount);
	}

	public async Task<RevenueCountsDto> GetRevenueCounts(CancellationToken cancellationToken)
	{
		var activeMemberships = dbContext.Memberships.AsNoTracking().Where(ms => ms.Status == MembershipStatus.Active);

		var membershipsByPlan = await activeMemberships
			.GroupBy(ms => ms.PlanId)
			.Select(g => new { PlanId = g.Key, Count = g.Count() })
			.ToListAsync(cancellationToken);
		var planIds = membershipsByPlan.Select(x => x.PlanId).ToArray();
		var plans = await dbContext.Plans
			.AsNoTracking()
			.Include(p => p.Fees)
			.Where(p => planIds.Contains(p.Id))
			.ToDictionaryAsync(p => p.Id, cancellationToken);

		var today = clock.Today;
		var byPlan = membershipsByPlan
			.Where(x => plans.ContainsKey(x.PlanId))
			.Select(x =>
			{
				var plan = plans[x.PlanId];
				var fee = plan.FeeAt(today)?.Amount;
				// La cuota de un plan bonificado es informativa: ninguna de sus afiliaciones la paga
				var bonified = plan.IsBonified ? x.Count : 0;
				return new RevenueLineDto(plan.Id, plan.Name, x.Count, fee, (fee ?? 0) * (x.Count - bonified), bonified);
			})
			.ToList();

		// Mismas inscripciones que en MonthlyTotal: las activas de afiliaciones activas (las bonificadas no suman)
		var enrollmentsBySport = await activeMemberships
			.SelectMany(ms => ms.Members)
			.SelectMany(m => m.Enrollments)
			.Where(e => e.Status == EnrollmentStatus.Active)
			.GroupBy(e => e.SportId)
			.Select(g => new SportCountDto(g.Key, g.Count(), g.Count(e => e.IsBonified)))
			.ToListAsync(cancellationToken);

		return new RevenueCountsDto(byPlan, enrollmentsBySport);
	}

	public async Task<CompositionDataDto> GetCompositionData(CancellationToken cancellationToken)
	{
		var activeMemberships = dbContext.Memberships.AsNoTracking().Where(ms => ms.Status == MembershipStatus.Active);
		var activeMembers = activeMemberships
			.SelectMany(ms => ms.Members, (ms, m) => new { ms.PlanId, Member = m })
			.Where(x => x.Member.Status == MemberStatus.Active);

		var membershipsByPlan = await activeMemberships
			.GroupBy(ms => ms.PlanId)
			.Select(g => new { PlanId = g.Key, Count = g.Count() })
			.ToDictionaryAsync(x => x.PlanId, x => x.Count, cancellationToken);
		var membersByPlan = await activeMembers
			.GroupBy(x => x.PlanId)
			.Select(g => new { PlanId = g.Key, Count = g.Count() })
			.ToDictionaryAsync(x => x.PlanId, x => x.Count, cancellationToken);

		var planIds = membershipsByPlan.Keys.ToArray();
		var plans = await dbContext.Plans
			.AsNoTracking()
			.Where(p => planIds.Contains(p.Id))
			.Select(p => new { p.Id, p.Name, p.Kind })
			.ToListAsync(cancellationToken);
		var byPlan = plans
			.Select(p => new PlanCompositionDto(
				p.Id, p.Name, p.Kind, membershipsByPlan[p.Id], membersByPlan.GetValueOrDefault(p.Id)))
			.OrderByDescending(p => p.Members)
			.ThenBy(p => p.Name)
			.ToList();

		var members = await activeMembers
			.Select(x => new ActiveMemberDataDto(x.Member.UserId, x.Member.BirthDate, x.Member.Gender))
			.ToListAsync(cancellationToken);

		return new CompositionDataDto(byPlan, members);
	}

	public async Task<AlertsDataDto> GetAlertsData(DateOnly bornUpTo, CancellationToken cancellationToken)
	{
		var activeMembers = dbContext.Memberships
			.AsNoTracking()
			.Where(ms => ms.Status == MembershipStatus.Active)
			.SelectMany(ms => ms.Members, (ms, m) => new { Membership = ms, Member = m })
			.Where(x => x.Member.Status == MemberStatus.Active);

		var minors = await activeMembers
			.Where(x => x.Member.UserId == null && x.Member.BirthDate <= bornUpTo)
			.Select(x => new MinorAlertDataDto(
				x.Member.Id,
				x.Membership.Id,
				x.Member.FirstName!,
				x.Member.LastName!,
				x.Member.BirthDate!.Value,
				x.Membership.Members.Where(h => h.IsHolder).Select(h => h.UserId).FirstOrDefault()))
			.ToListAsync(cancellationToken);

		var enrollments = await activeMembers
			.SelectMany(x => x.Member.Enrollments, (x, e) => new { x.Membership, x.Member, Enrollment = e })
			.Where(x => x.Enrollment.Status == EnrollmentStatus.Active)
			.Select(x => new EnrollmentAlertDataDto(
				x.Enrollment.Id,
				x.Membership.Id,
				x.Member.Id,
				x.Member.UserId,
				x.Member.FirstName,
				x.Member.LastName,
				x.Member.BirthDate,
				x.Enrollment.CategoryId))
			.ToListAsync(cancellationToken);

		return new AlertsDataDto(minors, enrollments);
	}

	public async Task<TrendsDto> GetTrends(int months, int approvalWindowDays, CancellationToken cancellationToken)
	{
		// Meses del club: se filtra desde el instante UTC en que empezó el primero y cada fecha se agrupa en hora local
		var now = clock.UtcNow;
		var today = clock.Today;
		var firstMonthDay = new DateOnly(today.Year, today.Month, 1).AddMonths(1 - months);
		var firstMonth = clock.StartOfDayUtc(firstMonthDay);

		var memberApprovals = await dbContext.Members
			.AsNoTracking()
			.Where(m => m.ApprovedAt >= firstMonth)
			.Select(m => m.ApprovedAt!.Value)
			.ToListAsync(cancellationToken);
		// Solo cuentan como bajas los que llegaron a ser socios (los de una solicitud rechazada o retirada, no)
		var memberExits = await dbContext.Members
			.AsNoTracking()
			.Where(m => m.ApprovedAt != null && m.RemovedAt >= firstMonth)
			.Select(m => m.RemovedAt!.Value)
			.ToListAsync(cancellationToken);
		var membershipApprovals = await dbContext.Memberships
			.AsNoTracking()
			.Where(ms => ms.ReviewedAt >= firstMonth && ms.Status != MembershipStatus.Rejected)
			.Select(ms => ms.ReviewedAt!.Value)
			.ToListAsync(cancellationToken);
		var enrollmentApprovals = await dbContext.Enrollments
			.AsNoTracking()
			.Where(e => e.ReviewedAt >= firstMonth && e.Status != EnrollmentStatus.Rejected)
			.Select(e => e.ReviewedAt!.Value)
			.ToListAsync(cancellationToken);

		static string MonthKey(DateOnly date) => date.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);
		string ClubMonthKey(DateTime utc) => MonthKey(DateOnly.FromDateTime(clock.ToClubTime(utc)));
		int CountIn(IEnumerable<DateTime> dates, string month) => dates.Count(d => ClubMonthKey(d) == month);

		var trend = Enumerable.Range(0, months)
			.Select(i => MonthKey(firstMonthDay.AddMonths(i)))
			.Select(month => new MonthTrendDto(
				month,
				CountIn(memberApprovals, month),
				CountIn(memberExits, month),
				CountIn(membershipApprovals, month),
				CountIn(enrollmentApprovals, month)))
			.ToList();

		// Tiempo de respuesta a lo que piden los socios: las altas de un Admin (pedidas y aprobadas por él) no cuentan
		var windowStart = now.AddDays(-approvalWindowDays);
		var membershipWaits = await dbContext.Memberships
			.AsNoTracking()
			.Where(ms => ms.ReviewedAt >= windowStart
				&& ms.Status != MembershipStatus.Rejected
				&& ms.ReviewedByUserId != ms.RequestedByUserId)
			.Select(ms => new { ms.RequestedAt, ReviewedAt = ms.ReviewedAt!.Value })
			.ToListAsync(cancellationToken);
		var enrollmentWaits = await dbContext.Enrollments
			.AsNoTracking()
			.Where(e => e.ReviewedAt >= windowStart
				&& e.Status != EnrollmentStatus.Rejected
				&& e.ReviewedByUserId != e.RequestedByUserId)
			.Select(e => new { e.RequestedAt, ReviewedAt = e.ReviewedAt!.Value })
			.ToListAsync(cancellationToken);

		double? AverageHours(IEnumerable<TimeSpan> waits) =>
			waits.Any() ? Math.Round(waits.Average(w => w.TotalHours), 1) : null;

		return new TrendsDto(
			trend,
			AverageHours(membershipWaits.Select(w => w.ReviewedAt - w.RequestedAt)),
			AverageHours(enrollmentWaits.Select(w => w.ReviewedAt - w.RequestedAt)),
			approvalWindowDays);
	}

	public async Task<PagedResult<MembershipSummaryDto>> SearchMemberships(
		MembershipSearchFilter filter,
		MembershipUserFilter users,
		int page,
		int pageSize,
		CancellationToken cancellationToken)
	{
		page = Math.Max(page, 1);
		pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

		var query = FilteredMemberships(filter, users);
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

	public async Task<IReadOnlyList<MembershipExportRow>> ExportMemberships(
		MembershipSearchFilter filter,
		MembershipUserFilter users,
		int limit,
		CancellationToken cancellationToken)
	{
		var rows = await FilteredMemberships(filter, users)
			.OrderByDescending(ms => ms.RequestedAt)
			.Take(Math.Max(limit, 1))
			.Select(ms => new
			{
				ms.Id,
				ms.Status,
				ms.PlanId,
				ms.RequestedAt,
				Members = ms.Members
					.Where(m => ListedMemberStatuses.Contains(m.Status))
					.OrderByDescending(m => m.IsHolder)
					.ThenBy(m => m.JoinedAt)
					.Select(m => new { m.UserId, m.MemberNumber, m.IsHolder, m.Status, m.FirstName, m.LastName })
					.ToList(),
				MemberCount = ms.Members.Count(m => LivingMemberStatuses.Contains(m.Status)),
				PendingMemberCount = ms.Members.Count(m => m.Status == MemberStatus.Pending),
				PendingEnrollmentCount = ms.Members.SelectMany(m => m.Enrollments).Count(e => e.Status == EnrollmentStatus.Pending),
			})
			.AsSplitQuery()
			.ToListAsync(cancellationToken);

		var planIds = rows.Select(r => r.PlanId).Distinct().ToArray();
		var plans = await dbContext.Plans
			.AsNoTracking()
			.Where(p => planIds.Contains(p.Id))
			.ToDictionaryAsync(p => p.Id, cancellationToken);

		// Nombre, email y teléfono de las cuentas: los completa el servicio desde Users
		return [.. rows.Select(r => new MembershipExportRow(
			r.Id,
			r.Status,
			plans[r.PlanId].Name,
			plans[r.PlanId].Kind,
			plans[r.PlanId].IsBonified,
			[.. r.Members.Select(m => new MembershipExportMember(
				m.UserId, m.MemberNumber, m.IsHolder, m.Status, m.FirstName ?? string.Empty, m.LastName ?? string.Empty))],
			r.MemberCount,
			r.PendingMemberCount,
			r.PendingEnrollmentCount,
			r.RequestedAt))];
	}

	/// <summary>Las afiliaciones que cumplen los filtros del listado (sin orden ni paginación).</summary>
	private IQueryable<Membership> FilteredMemberships(MembershipSearchFilter filter, MembershipUserFilter users)
	{
		var query = dbContext.Memberships.AsNoTracking();
		if (filter.Status is not null)
			query = query.Where(ms => ms.Status == filter.Status);
		if (filter.PendingMembers)
			query = query.Where(ms => ms.Members.Any(m => m.Status == MemberStatus.Pending));
		if (filter.PlanId is not null)
			query = query.Where(ms => ms.PlanId == filter.PlanId);

		var search = string.IsNullOrWhiteSpace(filter.Search) ? null : filter.Search.Trim();
		if (search is not null)
		{
			var ids = users.SearchUserIds?.ToArray() ?? [];
			var pattern = Like.Contains(search);
			// ILike: PostgreSQL distingue mayúsculas al comparar (nombres de los menores sin cuenta)
			query = query.Where(ms => ms.Members.Any(m =>
				(m.UserId != null && ids.Contains(m.UserId.Value))
				|| EF.Functions.ILike(m.FirstName!, pattern)
				|| EF.Functions.ILike(m.LastName!, pattern)));
		}

		if (filter.Gender is { } gender)
		{
			// El género de las cuentas vive en Users (llega como ids); el de los menores sin cuenta, en Members.
			// Cuentan los miembros no quitados ni rechazados: así también aparecen las afiliaciones terminadas.
			var ids = users.GenderUserIds?.ToArray() ?? [];
			query = query.Where(ms => ms.Members.Any(m =>
				ListedMemberStatuses.Contains(m.Status)
				&& ((m.UserId != null && ids.Contains(m.UserId.Value)) || (m.UserId == null && m.Gender == gender))));
		}

		return query;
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

		var today = clock.Today;
		var membership = approvedByUserId is { } adminUserId
			? Membership.CreateApproved(plan.Id, plan.Kind, holderUserId, holderBirthDate, adminUserId, today, clock.UtcNow)
			: Membership.Request(plan.Id, plan.Kind, holderUserId, holderBirthDate, requestedByUserId, today, clock.UtcNow);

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
			membership.ChangePlan(plan.Id, plan.Kind, holderBirthDate, clock.Today);
		}
		membership.Approve(adminUserId, clock.UtcNow);

		return await SaveStatusChange(membership, cancellationToken);
	}

	public async Task<MembershipDto> ChangePlan(Guid membershipId, Guid planId, DateOnly holderBirthDate, CancellationToken cancellationToken)
	{
		var membership = await FindMembership(membershipId, cancellationToken);
		if (planId == membership.PlanId)
			return await ToDto(membership, cancellationToken);

		var plan = await FindPlan(planId, cancellationToken);
		if (!plan.IsActive)
			throw new PlanNotAvailableException(planId);
		membership.ChangePlan(plan.Id, plan.Kind, holderBirthDate, clock.Today);

		return await SaveStatusChange(membership, cancellationToken);
	}

	public Task<MembershipDto> Reject(Guid membershipId, Guid adminUserId, string reason, CancellationToken cancellationToken) =>
		ChangeStatus(membershipId, m => m.Reject(adminUserId, reason, clock.UtcNow), cancellationToken);

	public Task<MembershipDto> Withdraw(Guid membershipId, CancellationToken cancellationToken) =>
		ChangeStatus(membershipId, m => m.Withdraw(clock.UtcNow), cancellationToken);

	public Task<MembershipDto> Suspend(Guid membershipId, CancellationToken cancellationToken) =>
		ChangeStatus(membershipId, m => m.Suspend(), cancellationToken);

	public Task<MembershipDto> Reactivate(Guid membershipId, CancellationToken cancellationToken) =>
		ChangeStatus(membershipId, m => m.Reactivate(), cancellationToken);

	public Task<MembershipDto> Cancel(Guid membershipId, CancellationToken cancellationToken) =>
		ChangeStatus(membershipId, m => m.Cancel(clock.UtcNow), cancellationToken);

	public async Task<MembershipDto> AddMemberWithAccount(Guid membershipId, Guid userId, bool addedByAdmin, CancellationToken cancellationToken)
	{
		var membership = await FindMembership(membershipId, cancellationToken);
		var plan = await FindPlan(membership.PlanId, cancellationToken);
		// Primero la regla del grupo (p. ej. "ya es miembro de esta afiliación") y después la global
		if (!membership.Members.Any(m => m.IsLiving && m.UserId == userId))
			await EnsureNoLivingMembership(userId, cancellationToken);

		var member = membership.AddMemberWithAccount(userId, plan.Kind, addedByAdmin, clock.UtcNow);
		return await SaveMemberChange(membership, member, cancellationToken);
	}

	public async Task<MembershipDto> AddMinor(Guid membershipId, AddMinorRequest request, bool addedByAdmin, CancellationToken cancellationToken)
	{
		var membership = await FindMembership(membershipId, cancellationToken);
		var plan = await FindPlan(membership.PlanId, cancellationToken);

		var member = membership.AddMinor(
			request.FirstName, request.LastName, request.BirthDate, request.Gender, plan.Kind, addedByAdmin, clock.Today, clock.UtcNow);
		return await SaveMemberChange(membership, member, cancellationToken);
	}

	public Task<MembershipDto> ApproveMember(Guid membershipId, Guid memberId, CancellationToken cancellationToken) =>
		ChangeMember(membershipId, memberId, (membership, member) => membership.ApproveMember(member, clock.UtcNow), cancellationToken);

	public Task<MembershipDto> RejectMember(Guid membershipId, Guid memberId, CancellationToken cancellationToken) =>
		ChangeMember(membershipId, memberId, (membership, member) => membership.RejectMember(member), cancellationToken);

	public Task<MembershipDto> RemoveMember(Guid membershipId, Guid memberId, CancellationToken cancellationToken) =>
		ChangeMember(membershipId, memberId, (membership, member) => membership.RemoveMember(member, clock.UtcNow), cancellationToken);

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
		var enrollment = membership.Enroll(member, category, gender, sportAge, requestedByUserId, approvedByUserId, clock.UtcNow);
		return await SaveEnrollmentChange(membership, enrollment, cancellationToken);
	}

	public Task<MembershipDto> ApproveEnrollment(Guid membershipId, Guid enrollmentId, Guid adminUserId, CancellationToken cancellationToken) =>
		ChangeEnrollment(membershipId, enrollmentId, (membership, _, enrollment) => membership.ApproveEnrollment(enrollment, adminUserId, clock.UtcNow), cancellationToken);

	public Task<MembershipDto> RejectEnrollment(
		Guid membershipId, Guid enrollmentId, Guid adminUserId, string reason, CancellationToken cancellationToken) =>
		ChangeEnrollment(membershipId, enrollmentId, (membership, _, enrollment) => membership.RejectEnrollment(enrollment, adminUserId, reason, clock.UtcNow), cancellationToken);

	public Task<MembershipDto> EndEnrollment(Guid membershipId, Guid enrollmentId, CancellationToken cancellationToken) =>
		ChangeEnrollment(membershipId, enrollmentId, (membership, _, enrollment) => membership.EndEnrollment(enrollment, clock.UtcNow), cancellationToken);

	public Task<MembershipDto> ChangeEnrollmentCategory(
		Guid membershipId, Guid enrollmentId, EnrollmentCategoryDto category, Gender gender, int sportAge, CancellationToken cancellationToken) =>
		ChangeEnrollment(
			membershipId,
			enrollmentId,
			(membership, _, enrollment) => membership.ChangeEnrollmentCategory(enrollment, category, gender, sportAge),
			cancellationToken);

	public Task<MembershipDto> BonifyEnrollment(Guid membershipId, Guid enrollmentId, Guid adminUserId, CancellationToken cancellationToken) =>
		ChangeEnrollment(membershipId, enrollmentId, (membership, _, enrollment) => membership.BonifyEnrollment(enrollment, adminUserId, clock.UtcNow), cancellationToken);

	public Task<MembershipDto> RemoveEnrollmentBonification(Guid membershipId, Guid enrollmentId, CancellationToken cancellationToken) =>
		ChangeEnrollment(membershipId, enrollmentId, (membership, _, enrollment) => membership.RemoveEnrollmentBonification(enrollment), cancellationToken);

	public async Task<PagedResult<EnrollmentSummaryDto>> SearchEnrollments(
		EnrollmentStatus? status, Guid? sportId, int page, int pageSize, CancellationToken cancellationToken)
	{
		page = Math.Max(page, 1);
		pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

		var query = FilteredEnrollments(status, sportId);
		var total = await query.CountAsync(cancellationToken);
		var items = await query
			.Skip((page - 1) * pageSize)
			.Take(pageSize)
			.ToListAsync(cancellationToken);

		return new PagedResult<EnrollmentSummaryDto>(items, total, page, pageSize);
	}

	public async Task<IReadOnlyList<EnrollmentSummaryDto>> ExportEnrollments(
		EnrollmentStatus? status, Guid? sportId, int limit, CancellationToken cancellationToken) =>
		await FilteredEnrollments(status, sportId)
			.Take(Math.Max(limit, 1))
			.ToListAsync(cancellationToken);

	/// <summary>
	/// Las inscripciones del listado, más recientes primero. Nombres de los socios con cuenta, deportes y categorías: los
	/// completa el servicio.
	/// </summary>
	private IQueryable<EnrollmentSummaryDto> FilteredEnrollments(EnrollmentStatus? status, Guid? sportId)
	{
		var query =
			from e in dbContext.Enrollments.AsNoTracking()
			join m in dbContext.Members on e.MemberId equals m.Id
			select new { Enrollment = e, Member = m };
		if (status is not null)
			query = query.Where(x => x.Enrollment.Status == status);
		if (sportId is not null)
			query = query.Where(x => x.Enrollment.SportId == sportId);

		return query
			.OrderByDescending(x => x.Enrollment.RequestedAt)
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
				x.Enrollment.RequestedAt,
				x.Enrollment.IsBonified));
	}

	public async Task<IReadOnlyList<CategoryEnrollmentCountDto>> GetEnrollmentCounts(Guid sportId, CancellationToken cancellationToken) =>
		[.. (await CountLivingEnrollments(sportId, cancellationToken))
			.Select(c => new CategoryEnrollmentCountDto(c.CategoryId, c.ActiveCount, c.PendingCount))];

	public Task<IReadOnlyList<SportCategoryEnrollmentCountDto>> GetAllEnrollmentCounts(CancellationToken cancellationToken) =>
		CountLivingEnrollments(null, cancellationToken);

	public async Task<IReadOnlyList<CategoryRosterEntryDto>> GetCategoryRoster(Guid categoryId, CancellationToken cancellationToken) =>
		await (
			from e in dbContext.Enrollments.AsNoTracking()
			join m in dbContext.Members on e.MemberId equals m.Id
			where e.CategoryId == categoryId && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Pending)
			select new CategoryRosterEntryDto(
				e.Id,
				e.Status,
				m.Id,
				m.UserId,
				m.MemberNumber,
				m.IsHolder,
				m.FirstName,
				m.LastName,
				m.BirthDate,
				m.Gender,
				dbContext.Members
					.Where(h => h.MembershipId == m.MembershipId && h.IsHolder)
					.Select(h => h.UserId)
					.FirstOrDefault()))
			.ToListAsync(cancellationToken);

	/// <summary>Inscripciones vivas (activas y pendientes) por categoría, de un deporte o de todos.</summary>
	private async Task<IReadOnlyList<SportCategoryEnrollmentCountDto>> CountLivingEnrollments(Guid? sportId, CancellationToken cancellationToken)
	{
		var query = dbContext.Enrollments
			.AsNoTracking()
			.Where(e => e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Pending);
		if (sportId is not null)
			query = query.Where(e => e.SportId == sportId);

		return await query
			.GroupBy(e => new { e.SportId, e.CategoryId })
			.Select(g => new SportCategoryEnrollmentCountDto(
				g.Key.SportId,
				g.Key.CategoryId,
				g.Count(e => e.Status == EnrollmentStatus.Active),
				g.Count(e => e.Status == EnrollmentStatus.Pending)))
			.ToListAsync(cancellationToken);
	}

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
			// ToListAsync y no SingleAsync: los operadores LINQ envuelven el SQL en una subconsulta, y nextval
			// dentro de una subconsulta podría evaluarse de más (gastaría números de la secuencia)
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
		return membership.ToDto(plan, clock.Today);
	}
}
