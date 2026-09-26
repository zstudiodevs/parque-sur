using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Members.Contracts.Services;

public interface IPlansService
{
    /// <param name="includeAll">Solo Admin: incluye los no públicos y los inactivos.</param>
    Task<OperationResult<IReadOnlyList<PlanDto>>> GetPlansAsync(bool includeAll, CancellationToken cancellationToken);
    Task<OperationResult<PlanDto>> GetPlanAsync(Guid planId, CancellationToken cancellationToken);
    Task<OperationResult<PlanDto>> CreatePlanAsync(CreatePlanRequest request, CancellationToken cancellationToken);
    Task<OperationResult<PlanDto>> UpdatePlanAsync(Guid planId, UpdatePlanRequest request, CancellationToken cancellationToken);
    Task<OperationResult<PlanDto>> SetPlanActiveAsync(Guid planId, bool isActive, CancellationToken cancellationToken);
    Task<OperationResult<IReadOnlyList<PlanFeeDto>>> GetFeesAsync(Guid planId, CancellationToken cancellationToken);
    Task<OperationResult<PlanFeeDto>> AddFeeAsync(Guid planId, AddPlanFeeRequest request, CancellationToken cancellationToken);
    Task<OperationResult<bool>> RemoveFeeAsync(Guid planId, Guid feeId, CancellationToken cancellationToken);
}
