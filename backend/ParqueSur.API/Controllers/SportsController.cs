using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParqueSur.API.Extensions;
using ParqueSur.Sports.Contracts.Dtos;
using ParqueSur.Sports.Contracts.Services;
using ParqueSur.Users.Contracts.Authorization;

namespace ParqueSur.API.Controllers;

/// <summary>Catálogo de deportes, categorías y aranceles. Lectura para cualquier usuario con sesión; escritura solo Admin.</summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
public class SportsController(ISportsService sportsService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<SportDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetSports([FromQuery] bool includeInactive, CancellationToken cancellationToken)
    {
        if (includeInactive && !User.IsStaff())
            return Forbid();

        var result = await sportsService.GetSportsAsync(includeInactive, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Un deporte con sus categorías. Los administradores ven también los inactivos.</summary>
    [HttpGet("{sportId:guid}")]
    [ProducesResponseType<SportDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSport(Guid sportId, CancellationToken cancellationToken)
    {
        var result = await sportsService.GetSportAsync(sportId, User.IsStaff(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [Authorize(Policy = Policies.Staff)]
    [HttpPost]
    [ProducesResponseType<SportDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateSport([FromBody] CreateSportRequest request, CancellationToken cancellationToken)
    {
        var result = await sportsService.CreateSportAsync(request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetSport), new { sportId = result.Value!.Id }, result.Value)
            : this.ToProblem(result);
    }

    [Authorize(Policy = Policies.Staff)]
    [HttpPut("{sportId:guid}")]
    [ProducesResponseType<SportDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateSport(Guid sportId, [FromBody] UpdateSportRequest request, CancellationToken cancellationToken)
    {
        var result = await sportsService.UpdateSportAsync(sportId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{sportId:guid}/activate")]
    [ProducesResponseType<SportDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> ActivateSport(Guid sportId, CancellationToken cancellationToken) =>
        SetSportActive(sportId, true, cancellationToken);

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{sportId:guid}/deactivate")]
    [ProducesResponseType<SportDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> DeactivateSport(Guid sportId, CancellationToken cancellationToken) =>
        SetSportActive(sportId, false, cancellationToken);

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{sportId:guid}/categories")]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddCategory(Guid sportId, [FromBody] SaveCategoryRequest request, CancellationToken cancellationToken)
    {
        var result = await sportsService.AddCategoryAsync(sportId, request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetSport), new { sportId }, result.Value)
            : this.ToProblem(result);
    }

    [Authorize(Policy = Policies.Staff)]
    [HttpPut("{sportId:guid}/categories/{categoryId:guid}")]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateCategory(Guid sportId, Guid categoryId, [FromBody] SaveCategoryRequest request, CancellationToken cancellationToken)
    {
        var result = await sportsService.UpdateCategoryAsync(sportId, categoryId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{sportId:guid}/categories/{categoryId:guid}/activate")]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> ActivateCategory(Guid sportId, Guid categoryId, CancellationToken cancellationToken) =>
        SetCategoryActive(sportId, categoryId, true, cancellationToken);

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{sportId:guid}/categories/{categoryId:guid}/deactivate")]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> DeactivateCategory(Guid sportId, Guid categoryId, CancellationToken cancellationToken) =>
        SetCategoryActive(sportId, categoryId, false, cancellationToken);

    /// <summary>Historial de aranceles, del más reciente al más antiguo (incluye los programados).</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpGet("{sportId:guid}/fees")]
    [ProducesResponseType<IReadOnlyList<SportFeeDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetFees(Guid sportId, CancellationToken cancellationToken)
    {
        var result = await sportsService.GetFeesAsync(sportId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{sportId:guid}/fees")]
    [ProducesResponseType<SportFeeDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddFee(Guid sportId, [FromBody] AddSportFeeRequest request, CancellationToken cancellationToken)
    {
        var result = await sportsService.AddFeeAsync(sportId, request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetFees), new { sportId }, result.Value)
            : this.ToProblem(result);
    }

    /// <summary>Quita un arancel programado. Los que ya empezaron no se pueden quitar.</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpDelete("{sportId:guid}/fees/{feeId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveFee(Guid sportId, Guid feeId, CancellationToken cancellationToken)
    {
        var result = await sportsService.RemoveFeeAsync(sportId, feeId, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result);
    }

    private async Task<IActionResult> SetSportActive(Guid sportId, bool isActive, CancellationToken cancellationToken)
    {
        var result = await sportsService.SetSportActiveAsync(sportId, isActive, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    private async Task<IActionResult> SetCategoryActive(Guid sportId, Guid categoryId, bool isActive, CancellationToken cancellationToken)
    {
        var result = await sportsService.SetCategoryActiveAsync(sportId, categoryId, isActive, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }
}
