using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Repositories;
using ParqueSur.Members.Domain.Entities;
using ParqueSur.Members.Persistence.Exceptions;
using ParqueSur.Members.Persistence.Extensions;
using ParqueSur.Members.Persistence.Mappings;
using ParqueSur.Shared.Time;

namespace ParqueSur.Members.Persistence;

internal class PlansRepository(
	ILogger<PlansRepository> logger,
	MembersDbContext dbContext,
	ClubClock clock) : IPlansRepository
{
	public async Task<IReadOnlyList<PlanDto>> GetPlans(bool includeAll, CancellationToken cancellationToken)
	{
		var plans = await dbContext.Plans
			.AsNoTracking()
			.Include(p => p.Fees)
			.Where(p => includeAll || (p.IsActive && p.IsPublic))
			.ToListAsync(cancellationToken);

		// Se ordena en memoria: Kind se guarda como string y en SQL quedaría alfabético (Family antes que Individual)
		var today = clock.Today;
		return [.. plans
			.OrderBy(p => p.Kind)
			.ThenBy(p => p.Name)
			.Select(p => p.ToDto(today))];
	}

	public async Task<PlanDto> GetPlan(Guid planId, CancellationToken cancellationToken)
	{
		var plan = await FindPlan(planId, cancellationToken);
		return plan.ToDto(clock.Today);
	}

	public async Task<PlanDto> CreatePlan(CreatePlanRequest request, CancellationToken cancellationToken)
	{
		var plan = MembershipPlan.Create(request.Name, request.Kind, request.Description, request.IsPublic, request.IsBonified);
		await EnsureUniqueName(plan.Name, plan.Id, cancellationToken);

		dbContext.Plans.Add(plan);
		await dbContext.SaveChangesChecked(cancellationToken);

		logger.LogPlanSaved(plan.Id);
		return plan.ToDto(clock.Today);
	}

	public async Task<PlanDto> UpdatePlan(Guid planId, UpdatePlanRequest request, CancellationToken cancellationToken)
	{
		var plan = await FindPlan(planId, cancellationToken);
		plan.SetName(request.Name);
		plan.SetDescription(request.Description);
		plan.SetVisibility(request.IsPublic, request.IsBonified);
		await EnsureUniqueName(plan.Name, plan.Id, cancellationToken);

		await dbContext.SaveChangesChecked(cancellationToken);

		logger.LogPlanSaved(plan.Id);
		return plan.ToDto(clock.Today);
	}

	public async Task<PlanDto> SetPlanActive(Guid planId, bool isActive, CancellationToken cancellationToken)
	{
		var plan = await FindPlan(planId, cancellationToken);
		if (isActive)
			plan.Activate();
		else
			plan.Deactivate();

		await dbContext.SaveChangesChecked(cancellationToken);

		logger.LogPlanSaved(plan.Id);
		return plan.ToDto(clock.Today);
	}

	public async Task<IReadOnlyList<PlanFeeDto>> GetFees(Guid planId, CancellationToken cancellationToken)
	{
		var plan = await FindPlan(planId, cancellationToken);
		return [.. plan.Fees.OrderByDescending(f => f.ValidFrom).Select(f => f.ToDto())];
	}

	public async Task<PlanFeeDto> AddFee(Guid planId, AddPlanFeeRequest request, CancellationToken cancellationToken)
	{
		var plan = await FindPlan(planId, cancellationToken);
		var fee = plan.AddFee(request.Amount, request.ValidFrom);

		await dbContext.SaveChangesChecked(cancellationToken);

		logger.LogPlanFeeAdded(fee.Id, plan.Id, fee.ValidFrom);
		return fee.ToDto();
	}

	public async Task RemoveFee(Guid planId, Guid feeId, CancellationToken cancellationToken)
	{
		var plan = await FindPlan(planId, cancellationToken);
		var fee = plan.FindFee(feeId) ?? throw new FeeNotFoundException(feeId);
		plan.RemoveFee(fee, clock.Today);

		await dbContext.SaveChangesChecked(cancellationToken);

		logger.LogPlanFeeRemoved(fee.Id, plan.Id);
	}

	private async Task<MembershipPlan> FindPlan(Guid planId, CancellationToken cancellationToken) =>
		await dbContext.Plans
			.Include(p => p.Fees)
			.SingleOrDefaultAsync(p => p.Id == planId, cancellationToken)
			?? throw new PlanNotFoundException(planId);

	private async Task EnsureUniqueName(string name, Guid planId, CancellationToken cancellationToken)
	{
		// La collation de la BD no distingue mayúsculas
		if (await dbContext.Plans.AnyAsync(p => p.Name == name && p.Id != planId, cancellationToken))
			throw new PlanNameAlreadyExistsException(name);
	}
}
