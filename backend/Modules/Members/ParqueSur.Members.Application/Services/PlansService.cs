using Microsoft.Extensions.Logging;
using ParqueSur.Members.Application.Extensions;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Repositories;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Members.Application.Services;

internal class PlansService(
    ILogger<PlansService> logger,
    IPlansRepository plansRepository) : IPlansService
{
    public Task<OperationResult<IReadOnlyList<PlanDto>>> GetPlansAsync(bool includeAll, CancellationToken cancellationToken) =>
        Run(nameof(GetPlansAsync), null, () => plansRepository.GetPlans(includeAll, cancellationToken));

    public Task<OperationResult<PlanDto>> GetPlanAsync(Guid planId, CancellationToken cancellationToken) =>
        Run(nameof(GetPlanAsync), planId, () => plansRepository.GetPlan(planId, cancellationToken));

    public Task<OperationResult<PlanDto>> CreatePlanAsync(CreatePlanRequest request, CancellationToken cancellationToken) =>
        Run(nameof(CreatePlanAsync), null, () => plansRepository.CreatePlan(request, cancellationToken));

    public Task<OperationResult<PlanDto>> UpdatePlanAsync(Guid planId, UpdatePlanRequest request, CancellationToken cancellationToken) =>
        Run(nameof(UpdatePlanAsync), planId, () => plansRepository.UpdatePlan(planId, request, cancellationToken));

    public Task<OperationResult<PlanDto>> SetPlanActiveAsync(Guid planId, bool isActive, CancellationToken cancellationToken) =>
        Run(nameof(SetPlanActiveAsync), planId, () => plansRepository.SetPlanActive(planId, isActive, cancellationToken));

    public Task<OperationResult<IReadOnlyList<PlanFeeDto>>> GetFeesAsync(Guid planId, CancellationToken cancellationToken) =>
        Run(nameof(GetFeesAsync), planId, () => plansRepository.GetFees(planId, cancellationToken));

    public Task<OperationResult<PlanFeeDto>> AddFeeAsync(Guid planId, AddPlanFeeRequest request, CancellationToken cancellationToken) =>
        Run(nameof(AddFeeAsync), planId, () => plansRepository.AddFee(planId, request, cancellationToken));

    public Task<OperationResult<bool>> RemoveFeeAsync(Guid planId, Guid feeId, CancellationToken cancellationToken) =>
        Run(nameof(RemoveFeeAsync), planId, async () =>
        {
            await plansRepository.RemoveFee(planId, feeId, cancellationToken);
            return true;
        });

    /// <summary>Ejecuta la operación y traduce las excepciones de dominio/persistencia a un resultado fallido.</summary>
    private async Task<OperationResult<T>> Run<T>(string operation, Guid? planId, Func<Task<T>> action)
    {
        try
        {
            return OperationResult<T>.Success(await action());
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogPlansOperationFailed(operation, planId, ex);
            return OperationResult<T>.Failure(ex);
        }
    }
}
