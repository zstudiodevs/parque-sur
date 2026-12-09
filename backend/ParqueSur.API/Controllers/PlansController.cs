using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParqueSur.API.Extensions;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Users.Contracts.Authorization;

namespace ParqueSur.API.Controllers;

/// <summary>Planes de afiliación (tipos de socio) y sus cuotas. Listado público para cualquier usuario con sesión; el resto, Admin.</summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
public class PlansController(IPlansService plansService) : ControllerBase
{
    /// <summary>Planes que se ofrecen en la autogestión (activos y públicos). Con <c>includeAll</c> (Admin), todos.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PlanDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetPlans([FromQuery] bool includeAll, CancellationToken cancellationToken)
    {
        if (includeAll && !User.IsStaff())
            return Forbid();

        var result = await plansService.GetPlansAsync(includeAll, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [Authorize(Policy = Policies.Staff)]
    [HttpGet("{planId:guid}")]
    [ProducesResponseType<PlanDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPlan(Guid planId, CancellationToken cancellationToken)
    {
        var result = await plansService.GetPlanAsync(planId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [Authorize(Policy = Policies.Staff)]
    [HttpPost]
    [ProducesResponseType<PlanDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreatePlan([FromBody] CreatePlanRequest request, CancellationToken cancellationToken)
    {
        var result = await plansService.CreatePlanAsync(request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetPlan), new { planId = result.Value!.Id }, result.Value)
            : this.ToProblem(result);
    }

    [Authorize(Policy = Policies.Staff)]
    [HttpPut("{planId:guid}")]
    [ProducesResponseType<PlanDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdatePlan(Guid planId, [FromBody] UpdatePlanRequest request, CancellationToken cancellationToken)
    {
        var result = await plansService.UpdatePlanAsync(planId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{planId:guid}/activate")]
    [ProducesResponseType<PlanDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> ActivatePlan(Guid planId, CancellationToken cancellationToken) =>
        SetPlanActive(planId, true, cancellationToken);

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{planId:guid}/deactivate")]
    [ProducesResponseType<PlanDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> DeactivatePlan(Guid planId, CancellationToken cancellationToken) =>
        SetPlanActive(planId, false, cancellationToken);

    /// <summary>Historial de cuotas, de la más reciente a la más antigua (incluye las programadas).</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpGet("{planId:guid}/fees")]
    [ProducesResponseType<IReadOnlyList<PlanFeeDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetFees(Guid planId, CancellationToken cancellationToken)
    {
        var result = await plansService.GetFeesAsync(planId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{planId:guid}/fees")]
    [ProducesResponseType<PlanFeeDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddFee(Guid planId, [FromBody] AddPlanFeeRequest request, CancellationToken cancellationToken)
    {
        var result = await plansService.AddFeeAsync(planId, request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetFees), new { planId }, result.Value)
            : this.ToProblem(result);
    }

    /// <summary>Quita una cuota programada. Las que ya empezaron no se pueden quitar.</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpDelete("{planId:guid}/fees/{feeId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveFee(Guid planId, Guid feeId, CancellationToken cancellationToken)
    {
        var result = await plansService.RemoveFeeAsync(planId, feeId, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result);
    }

    private async Task<IActionResult> SetPlanActive(Guid planId, bool isActive, CancellationToken cancellationToken)
    {
        var result = await plansService.SetPlanActiveAsync(planId, isActive, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }
}
