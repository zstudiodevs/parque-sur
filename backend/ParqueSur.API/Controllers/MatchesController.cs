using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParqueSur.API.Extensions;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Contracts.Services;
using ParqueSur.Users.Contracts.Authorization;

namespace ParqueSur.API.Controllers;

/// <summary>
/// Partidos con citación. Los gestionan los entrenadores de la categoría y los Admin; los ven y contestan los citados (y
/// los titulares de sus grupos). Los permisos los decide el servicio con los datos de Members.
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
public class MatchesController(IMatchesService matchesService) : ControllerBase
{
    private bool IsAdmin => User.IsInRole(Roles.Admin);

    /// <summary>Próximos partidos del usuario (desde hoy): los que entrena y en los que está citado él o su grupo.</summary>
    [HttpGet("me")]
    [ProducesResponseType<IReadOnlyList<MatchDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyUpcoming(CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await matchesService.GetMyUpcomingAsync(userId, IsAdmin, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Partidos de una categoría (próximos, o todos con <c>includePast</c>): entrenador o Admin.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MatchDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetByCategory(
        [FromQuery] Guid categoryId, [FromQuery] bool includePast = false, CancellationToken cancellationToken = default)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await matchesService.GetByCategoryAsync(userId, IsAdmin, categoryId, includePast, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [HttpGet("{matchId:guid}")]
    [ProducesResponseType<MatchDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid matchId, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await matchesService.GetAsync(userId, IsAdmin, matchId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [HttpPost]
    [ProducesResponseType<MatchDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create(CreateMatchRequest request, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await matchesService.CreateAsync(userId, IsAdmin, request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { matchId = result.Value!.Id }, result.Value)
            : this.ToProblem(result);
    }

    [HttpPut("{matchId:guid}")]
    [ProducesResponseType<MatchDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid matchId, UpdateMatchRequest request, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await matchesService.UpdateAsync(userId, IsAdmin, matchId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>La citación completa (los que no están en la lista dejan de estar citados).</summary>
    [HttpPut("{matchId:guid}/callups")]
    [ProducesResponseType<MatchDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetCallups(Guid matchId, SetCallupsRequest request, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await matchesService.SetCallupsAsync(userId, IsAdmin, matchId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [HttpPost("{matchId:guid}/cancel")]
    [ProducesResponseType<MatchDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(Guid matchId, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await matchesService.CancelAsync(userId, IsAdmin, matchId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Confirma o no la asistencia de un citado (él mismo o el titular de su grupo).</summary>
    [HttpPost("{matchId:guid}/callups/{memberId:guid}/response")]
    [ProducesResponseType<MatchDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Respond(Guid matchId, Guid memberId, RespondCallupRequest request, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await matchesService.RespondAsync(userId, IsAdmin, matchId, memberId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }
}
