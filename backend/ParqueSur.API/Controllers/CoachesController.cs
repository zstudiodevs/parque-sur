using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParqueSur.API.Export;
using ParqueSur.API.Extensions;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Shared.Time;
using ParqueSur.Users.Contracts.Authorization;

namespace ParqueSur.API.Controllers;

/// <summary>
/// Entrenadores. Es entrenador quien tiene alguna asignación vigente a una categoría (no es un rol de Identity):
/// <c>me</c> es su panel; el resto, la gestión de las asignaciones (Admin).
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
public class CoachesController(ICoachesService coachesService) : ControllerBase
{
    /// <summary>Categorías vigentes del entrenador de la sesión, por deporte, con sus inscriptos. Vacío si no entrena.</summary>
    [HttpGet("me")]
    [ProducesResponseType<CoachDashboardDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId))
            return Unauthorized();

        var result = await coachesService.GetMyDashboardAsync(userId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Plantel de una categoría que entrena el usuario de la sesión (403 si no la entrena hoy).</summary>
    [HttpGet("me/categories/{categoryId:guid}/players")]
    [ProducesResponseType<CoachRosterDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyRoster(Guid categoryId, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId))
            return Unauthorized();

        var result = await coachesService.GetMyRosterAsync(userId, categoryId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>
    /// El plantel como planilla de Excel (mismo permiso que el plantel), con los jugadores que coinciden con
    /// <paramref name="search"/> (nombre o número de socio, como el buscador de la pantalla).
    /// </summary>
    [HttpGet("me/categories/{categoryId:guid}/players/export")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, ExcelExport.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExportMyRoster(
        Guid categoryId, [FromQuery] string? search, [FromServices] ClubClock clock, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId))
            return Unauthorized();

        var result = await coachesService.GetMyRosterAsync(userId, categoryId, cancellationToken);
        if (!result.IsSuccess)
            return this.ToProblem(result);

        var roster = result.Value!;
        return ExcelExport.File(
            "plantel", "Plantel", ClubExports.Roster, roster.Players.Where(p => ClubExports.MatchesPlayer(p, search)), clock.Today);
    }

    /// <summary>Asignaciones vigentes y programadas (y, con <c>includeEnded</c>, también las terminadas).</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CoachAssignmentDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] Guid? sportId, [FromQuery] bool includeEnded = false, CancellationToken cancellationToken = default)
    {
        var result = await coachesService.SearchAsync(sportId, includeEnded, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Asigna un socio activo (por el email de su cuenta) como entrenador de una categoría.</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpPost]
    [ProducesResponseType<CoachAssignmentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Assign([FromBody] AssignCoachRequest request, CancellationToken cancellationToken)
    {
        var result = await coachesService.AssignAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Deja de entrenar la categoría desde hoy (si no había empezado, la asignación se borra).</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{assignmentId:guid}/end")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> End(Guid assignmentId, CancellationToken cancellationToken)
    {
        var result = await coachesService.EndAsync(assignmentId, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result);
    }
}
