using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParqueSur.API.Extensions;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Contracts.Services;
using ParqueSur.Users.Contracts.Authorization;

namespace ParqueSur.API.Controllers;

/// <summary>
/// Entrenamientos: horarios fijos por categoría (los gestionan sus entrenadores y los Admin) y los días suspendidos. Los
/// permisos los decide el servicio con los datos de Members.
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TrainingsController(ITrainingsService trainingsService) : ControllerBase
{
    private bool IsAdmin => User.IsInRole(Roles.Admin);

    /// <summary>Entrenamientos de los próximos días (7 por defecto, hasta 28) que entrena el usuario o en los que juega alguien de su grupo.</summary>
    [HttpGet("me")]
    [ProducesResponseType<IReadOnlyList<TrainingOccurrenceDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyUpcoming([FromQuery] int days = 7, CancellationToken cancellationToken = default)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await trainingsService.GetMyUpcomingAsync(userId, IsAdmin, days, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Horarios de una categoría: entrenador o Admin.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<TrainingSlotDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetByCategory([FromQuery] Guid categoryId, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await trainingsService.GetByCategoryAsync(userId, IsAdmin, categoryId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [HttpPost]
    [ProducesResponseType<TrainingSlotDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create(CreateTrainingSlotRequest request, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await trainingsService.CreateAsync(userId, IsAdmin, request, cancellationToken);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : this.ToProblem(result);
    }

    [HttpPut("{slotId:guid}")]
    [ProducesResponseType<TrainingSlotDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid slotId, UpdateTrainingSlotRequest request, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await trainingsService.UpdateAsync(userId, IsAdmin, slotId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [HttpDelete("{slotId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid slotId, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await trainingsService.DeleteAsync(userId, IsAdmin, slotId, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result);
    }

    /// <summary>Suspende el entrenamiento de un día (con motivo opcional) y avisa a los jugadores.</summary>
    [HttpPost("{slotId:guid}/cancellations")]
    [ProducesResponseType<TrainingSlotDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(Guid slotId, CancelTrainingRequest request, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await trainingsService.CancelAsync(userId, IsAdmin, slotId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Vuelve a entrenarse un día suspendido (<paramref name="date"/>: <c>yyyy-MM-dd</c>).</summary>
    [HttpDelete("{slotId:guid}/cancellations/{date}")]
    [ProducesResponseType<TrainingSlotDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Restore(Guid slotId, DateOnly date, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await trainingsService.RestoreAsync(userId, IsAdmin, slotId, date, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }
}
