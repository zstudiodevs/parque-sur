using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ParqueSur.Billing.Contracts;
using ParqueSur.Billing.Contracts.Dtos;
using ParqueSur.Billing.Contracts.Enums;
using ParqueSur.Billing.Contracts.Repositories;
using ParqueSur.Billing.Domain.Entities;
using ParqueSur.Billing.Persistence.Exceptions;
using ParqueSur.Billing.Persistence.Extensions;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.Time;

namespace ParqueSur.Billing.Persistence;

internal class BillingRepository(ILogger<BillingRepository> logger, BillingDbContext dbContext, ClubClock clock) : IBillingRepository
{
	// Errores de SQL Server por clave duplicada en un índice único
	private static readonly int[] UniqueViolationErrors = [2601, 2627];

	/// <summary>Las que tienen algo por pagar (en la BD: sin calcular el saldo).</summary>
	private static readonly ChargeStatus[] OpenStatuses = [ChargeStatus.Pending, ChargeStatus.PartiallyPaid];

	public async Task<AccountDataDto> GetAccount(Guid membershipId, CancellationToken cancellationToken)
	{
		var charges = await dbContext.Charges
			.AsNoTracking()
			.Include(c => c.Lines)
			.Where(c => c.MembershipId == membershipId)
			.OrderByDescending(c => c.Month)
			.ThenByDescending(c => c.CreatedAt)
			.ToListAsync(cancellationToken);
		var payments = await dbContext.Payments
			.AsNoTracking()
			.Include(p => p.Allocations)
			.Where(p => p.MembershipId == membershipId)
			.OrderByDescending(p => p.PaidOn)
			.ThenByDescending(p => p.RegisteredAt)
			.ToListAsync(cancellationToken);

		var today = clock.Today;
		var months = charges.ToDictionary(c => c.Id, c => BillingMonth.ToText(c.Month));
		return new AccountDataDto(
			membershipId,
			charges.Sum(c => c.Balance),
			charges.Where(c => c.IsOverdueOn(today)).Sum(c => c.Balance),
			[.. charges.Select(c => ToDto(c, today))],
			[.. payments.Select(p => ToDto(p, months))]);
	}

	public Task<bool> IsPeriodGenerated(DateOnly month, CancellationToken cancellationToken) =>
		dbContext.Periods.AnyAsync(p => p.Month == month, cancellationToken);

	public async Task<int> GeneratePeriod(DateOnly month, IReadOnlyList<NewChargeDto> charges, CancellationToken cancellationToken)
	{
		if (await IsPeriodGenerated(month, cancellationToken))
			return 0;

		var existing = (await dbContext.Charges
			.Where(c => c.Month == month && c.Status != ChargeStatus.Voided)
			.Select(c => c.MembershipId)
			.ToListAsync(cancellationToken)).ToHashSet();
		var created = charges
			.Where(c => !existing.Contains(c.MembershipId))
			.DistinctBy(c => c.MembershipId)
			.Select(c => Create(month, c, createdByUserId: null))
			.ToList();

		dbContext.Charges.AddRange(created);
		dbContext.Periods.Add(BillingPeriod.Create(month, created.Count, clock.UtcNow));
		try
		{
			await dbContext.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateException ex) when (IsUniqueViolation(ex))
		{
			// Otro proceso generó el mes (o una cuota) al mismo tiempo: no se genera nada
			return 0;
		}

		logger.LogPeriodGenerated(BillingMonth.ToText(month), created.Count);
		return created.Count;
	}

	public async Task<Guid> CreateCharge(DateOnly month, NewChargeDto charge, Guid createdByUserId, CancellationToken cancellationToken)
	{
		if (await dbContext.Charges.AnyAsync(
			c => c.MembershipId == charge.MembershipId && c.Month == month && c.Status != ChargeStatus.Voided, cancellationToken))
			throw new ChargeAlreadyExistsException(month);

		var created = Create(month, charge, createdByUserId);
		dbContext.Charges.Add(created);
		try
		{
			await dbContext.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateException ex) when (IsUniqueViolation(ex))
		{
			throw new ChargeAlreadyExistsException(month);
		}

		logger.LogChargeCreated(created.Id, BillingMonth.ToText(month), created.MembershipId);
		return created.MembershipId;
	}

	public async Task<Guid> VoidCharge(Guid chargeId, string reason, Guid userId, CancellationToken cancellationToken)
	{
		var charge = await dbContext.Charges.SingleOrDefaultAsync(c => c.Id == chargeId, cancellationToken)
			?? throw new ChargeNotFoundException(chargeId);
		charge.Void(reason, userId, clock.UtcNow);
		await dbContext.SaveChangesAsync(cancellationToken);

		logger.LogChargeVoided(chargeId);
		return charge.MembershipId;
	}

	public async Task<Guid> RegisterPayment(Guid membershipId, RegisterPaymentRequest request, Guid userId, CancellationToken cancellationToken)
	{
		var charges = await dbContext.Charges
			.Where(c => c.MembershipId == membershipId && OpenStatuses.Contains(c.Status))
			.ToListAsync(cancellationToken);
		var today = clock.Today;
		var payment = Payment.Register(
			membershipId, request.Amount, request.Method, request.PaidOn ?? today, request.Note, userId, charges, today, clock.UtcNow);
		dbContext.Payments.Add(payment);
		await dbContext.SaveChangesAsync(cancellationToken);

		logger.LogPaymentRegistered(payment.Id, payment.Amount, membershipId);
		return payment.Id;
	}

	public async Task<Guid> VoidPayment(Guid paymentId, string reason, Guid userId, CancellationToken cancellationToken)
	{
		var payment = await dbContext.Payments
			.Include(p => p.Allocations)
			.SingleOrDefaultAsync(p => p.Id == paymentId, cancellationToken)
			?? throw new PaymentNotFoundException(paymentId);
		var chargeIds = payment.Allocations.Select(a => a.ChargeId).ToArray();
		var charges = await dbContext.Charges.Where(c => chargeIds.Contains(c.Id)).ToListAsync(cancellationToken);
		payment.Void(reason, userId, charges, clock.UtcNow);
		await dbContext.SaveChangesAsync(cancellationToken);

		logger.LogPaymentVoided(paymentId);
		return payment.MembershipId;
	}

	public async Task<PagedResult<DebtorDataDto>> SearchDebtors(
		int minOverdueCount, IReadOnlyCollection<Guid>? holderUserIds, int page, int pageSize, CancellationToken cancellationToken)
	{
		var query = Overdue(clock.Today);
		if (holderUserIds is not null)
		{
			var ids = holderUserIds.ToArray();
			query = query.Where(c => ids.Contains(c.HolderUserId));
		}

		var min = Math.Max(1, minOverdueCount);
		var debtors = query
			.GroupBy(c => new { c.MembershipId, c.HolderUserId })
			.Select(g => new
			{
				g.Key.MembershipId,
				g.Key.HolderUserId,
				Count = g.Count(),
				Amount = g.Sum(c => c.Total - c.PaidAmount),
				Oldest = g.Min(c => c.DueDate),
			})
			.Where(d => d.Count >= min);

		var total = await debtors.CountAsync(cancellationToken);
		var items = await debtors
			.OrderBy(d => d.Oldest)
			.ThenByDescending(d => d.Amount)
			.ThenBy(d => d.MembershipId)
			.Skip((page - 1) * pageSize)
			.Take(pageSize)
			.ToListAsync(cancellationToken);

		// Todas las cuotas con saldo de la página (también la que todavía no venció), para el detalle por mes
		var membershipIds = items.Select(d => d.MembershipId).ToArray();
		var today = clock.Today;
		var open = (await dbContext.Charges
			.AsNoTracking()
			.Where(c => membershipIds.Contains(c.MembershipId) && OpenStatuses.Contains(c.Status))
			.OrderBy(c => c.Month)
			.Select(c => new { c.MembershipId, c.Month, c.DueDate, Balance = c.Total - c.PaidAmount })
			.ToListAsync(cancellationToken))
			.ToLookup(c => c.MembershipId);

		return new PagedResult<DebtorDataDto>(
			[.. items.Select(d => new DebtorDataDto(
				d.MembershipId,
				d.HolderUserId,
				d.Count,
				d.Amount,
				d.Oldest,
				[.. open[d.MembershipId].Select(c => new PendingChargeDto(BillingMonth.ToText(c.Month), c.DueDate, c.Balance, c.DueDate < today))]))],
			total,
			page,
			pageSize);
	}

	public async Task<BillingStatsDto> GetStats(CancellationToken cancellationToken)
	{
		var today = clock.Today;
		var month = BillingMonth.Of(today);
		var nextMonth = month.AddMonths(1);

		var monthCharges = dbContext.Charges.AsNoTracking().Where(c => c.Month == month && c.Status != ChargeStatus.Voided);
		var overdue = Overdue(today);

		var billed = await monthCharges.SumAsync(c => c.Total, cancellationToken);
		var pending = await monthCharges.SumAsync(c => c.Total - c.PaidAmount, cancellationToken);
		var collected = await dbContext.Payments
			.AsNoTracking()
			.Where(p => p.Status == PaymentStatus.Active && p.PaidOn >= month && p.PaidOn < nextMonth)
			.SumAsync(p => p.Amount, cancellationToken);
		var overdueAmount = await overdue.SumAsync(c => c.Total - c.PaidAmount, cancellationToken);

		var withDebt = overdue.Select(c => c.MembershipId).Distinct();
		var debtors = await withDebt.CountAsync(cancellationToken);
		var upToDate = await monthCharges
			.Select(c => c.MembershipId)
			.Distinct()
			.CountAsync(id => !withDebt.Contains(id), cancellationToken);

		return new BillingStatsDto(
			BillingMonth.ToText(month),
			await IsPeriodGenerated(month, cancellationToken),
			billed,
			collected,
			pending,
			overdueAmount,
			upToDate,
			debtors);
	}

	public async Task<IReadOnlyList<DuesReminderDto>> GetDueReminders(DateOnly month, DateOnly today, CancellationToken cancellationToken)
	{
		var due = await dbContext.Charges
			.AsNoTracking()
			.Where(c => c.Month == month && OpenStatuses.Contains(c.Status) && c.ReminderSentAt == null && c.DueDate >= today)
			.OrderBy(c => c.CreatedAt)
			.Select(c => new { c.Id, c.MembershipId, c.HolderUserId, c.Month, c.DueDate, Balance = c.Total - c.PaidAmount })
			.ToListAsync(cancellationToken);
		if (due.Count == 0)
			return [];

		// Lo que sigue debiendo cada afiliación de los meses anteriores
		var membershipIds = due.Select(c => c.MembershipId).Distinct().ToArray();
		var previous = (await dbContext.Charges
			.AsNoTracking()
			.Where(c => membershipIds.Contains(c.MembershipId) && OpenStatuses.Contains(c.Status) && c.Month < month)
			.OrderBy(c => c.Month)
			.Select(c => new { c.MembershipId, c.Month, c.DueDate, Balance = c.Total - c.PaidAmount })
			.ToListAsync(cancellationToken))
			.ToLookup(c => c.MembershipId);

		return [.. due.Select(c => new DuesReminderDto(
			c.Id,
			c.MembershipId,
			c.HolderUserId,
			BillingMonth.ToText(c.Month),
			c.DueDate,
			c.Balance,
			[.. previous[c.MembershipId].Select(p => new PendingChargeDto(BillingMonth.ToText(p.Month), p.DueDate, p.Balance, p.DueDate < today))]))];
	}

	public async Task MarkReminded(IReadOnlyCollection<Guid> chargeIds, CancellationToken cancellationToken)
	{
		var ids = chargeIds.ToArray();
		var charges = await dbContext.Charges.Where(c => ids.Contains(c.Id)).ToListAsync(cancellationToken);
		var now = clock.UtcNow;
		foreach (var charge in charges)
			charge.MarkReminded(now);
		await dbContext.SaveChangesAsync(cancellationToken);

		logger.LogChargesReminded(charges.Count);
	}

	/// <summary>Cuotas vencidas con saldo.</summary>
	private IQueryable<MonthlyCharge> Overdue(DateOnly today) =>
		dbContext.Charges.AsNoTracking().Where(c => OpenStatuses.Contains(c.Status) && c.DueDate < today);

	private static MonthlyCharge Create(DateOnly month, NewChargeDto charge, Guid? createdByUserId) =>
		MonthlyCharge.Create(
			charge.MembershipId, charge.HolderUserId, month, charge.Lines.Select(l => (l.Kind, l.Description, l.Amount)), createdByUserId);

	private static bool IsUniqueViolation(DbUpdateException ex) =>
		ex.InnerException is SqlException sql && UniqueViolationErrors.Contains(sql.Number);

	private static ChargeDto ToDto(MonthlyCharge charge, DateOnly today) => new(
		charge.Id,
		BillingMonth.ToText(charge.Month),
		charge.DueDate,
		charge.Total,
		charge.PaidAmount,
		charge.Balance,
		charge.Status,
		charge.IsOverdueOn(today),
		[.. charge.Lines.OrderBy(l => l.Position).Select(l => new ChargeLineDto(l.Kind, l.Description, l.Amount))],
		charge.VoidReason);

	/// <summary>Las aplicaciones de un pago anulado ya no cuentan: no se muestran.</summary>
	private static PaymentDto ToDto(Payment payment, IReadOnlyDictionary<Guid, string> months) => new(
		payment.Id,
		payment.Amount,
		payment.PaidOn,
		payment.Method,
		payment.Note,
		payment.Status,
		payment.VoidReason,
		payment.RegisteredAt,
		payment.Status == PaymentStatus.Voided
			? []
			: [.. payment.Allocations
				.Select(a => new PaymentAllocationDto(a.ChargeId, months.GetValueOrDefault(a.ChargeId, string.Empty), a.Amount))
				.OrderBy(a => a.Month)]);
}
