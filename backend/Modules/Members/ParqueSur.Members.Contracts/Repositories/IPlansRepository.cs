using ParqueSur.Members.Contracts.Dtos;

namespace ParqueSur.Members.Contracts.Repositories;

public interface IPlansRepository
{
    /// <param name="includeAll">Incluye los no públicos y los inactivos (administración).</param>
    Task<IReadOnlyList<PlanDto>> GetPlans(bool includeAll, CancellationToken cancellationToken);
    Task<PlanDto> GetPlan(Guid planId, CancellationToken cancellationToken);
    Task<PlanDto> CreatePlan(CreatePlanRequest request, CancellationToken cancellationToken);
    Task<PlanDto> UpdatePlan(Guid planId, UpdatePlanRequest request, CancellationToken cancellationToken);
    Task<PlanDto> SetPlanActive(Guid planId, bool isActive, CancellationToken cancellationToken);
    Task<IReadOnlyList<PlanFeeDto>> GetFees(Guid planId, CancellationToken cancellationToken);
    Task<PlanFeeDto> AddFee(Guid planId, AddPlanFeeRequest request, CancellationToken cancellationToken);
    Task RemoveFee(Guid planId, Guid feeId, CancellationToken cancellationToken);
}
