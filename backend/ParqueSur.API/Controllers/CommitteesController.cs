using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParqueSur.API.Extensions;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Users.Contracts.Authorization;

namespace ParqueSur.API.Controllers;

/// <summary>
/// Subcomisiones de los deportes. Integra la subcomisión quien tiene una asignación vigente al deporte (no es un rol
/// de Identity) y gestiona los partidos y entrenamientos de todas sus categorías: <c>me</c> es su panel; el resto, la
/// gestión de los integrantes (Admin y Secretaría).
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
public class CommitteesController(ICommitteesService committeesService) : ControllerBase
{
    /// <summary>Deportes cuya subcomisión integra hoy el usuario de la sesión, con sus categorías. Vacío si ninguno.</summary>
    [HttpGet("me")]
    [ProducesResponseType<CommitteeDashboardDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId))
            return Unauthorized();

        var result = await committeesService.GetMyDashboardAsync(userId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Integrantes vigentes y programados (y, con <c>includeEnded</c>, también los que terminaron).</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CommitteeAssignmentDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] Guid? sportId, [FromQuery] bool includeEnded = false, CancellationToken cancellationToken = default)
    {
        var result = await committeesService.SearchAsync(sportId, includeEnded, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Suma un socio activo (por el email de su cuenta) a la subcomisión de un deporte.</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpPost]
    [ProducesResponseType<CommitteeAssignmentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Assign([FromBody] AssignCommitteeRequest request, CancellationToken cancellationToken)
    {
        var result = await committeesService.AssignAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Deja la subcomisión desde hoy (si no había empezado, la asignación se borra).</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{assignmentId:guid}/end")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> End(Guid assignmentId, CancellationToken cancellationToken)
    {
        var result = await committeesService.EndAsync(assignmentId, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result);
    }
}
