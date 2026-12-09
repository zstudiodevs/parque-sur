using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParqueSur.API.Extensions;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Contracts.Services;
using ParqueSur.Users.Contracts.Authorization;

namespace ParqueSur.API.Controllers;

/// <summary>
/// Eventos de los deportes. Los gestionan los Admin y la subcomisión del deporte; los ven y contestan (opcional) los
/// jugadores del deporte o de las categorías elegidas y sus titulares. Los permisos los decide el servicio.
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
public class SportEventsController(ISportEventsService sportEventsService) : ControllerBase
{
    private bool IsAdmin => User.IsInRole(Roles.Admin);

    /// <summary>Próximos eventos del usuario (desde hoy): los de su subcomisión y los dirigidos a él o a su grupo.</summary>
    [HttpGet("me")]
    [ProducesResponseType<IReadOnlyList<SportEventDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyUpcoming(CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await sportEventsService.GetMyUpcomingAsync(userId, IsAdmin, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Eventos de un deporte (próximos, o todos con <c>includePast</c>): Admin o subcomisión.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<SportEventDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetBySport(
        [FromQuery] Guid sportId, [FromQuery] bool includePast = false, CancellationToken cancellationToken = default)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await sportEventsService.GetBySportAsync(userId, IsAdmin, sportId, includePast, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [HttpGet("{eventId:guid}")]
    [ProducesResponseType<SportEventDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid eventId, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await sportEventsService.GetAsync(userId, IsAdmin, eventId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [HttpPost]
    [ProducesResponseType<SportEventDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create(CreateSportEventRequest request, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await sportEventsService.CreateAsync(userId, IsAdmin, request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { eventId = result.Value!.Id }, result.Value)
            : this.ToProblem(result);
    }

    [HttpPut("{eventId:guid}")]
    [ProducesResponseType<SportEventDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid eventId, UpdateSportEventRequest request, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await sportEventsService.UpdateAsync(userId, IsAdmin, eventId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [HttpPost("{eventId:guid}/cancel")]
    [ProducesResponseType<SportEventDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(Guid eventId, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await sportEventsService.CancelAsync(userId, IsAdmin, eventId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Va o no va (el propio socio o el titular de su grupo). Es opcional: sin respuesta cuenta como que no va.</summary>
    [HttpPost("{eventId:guid}/responses/{memberId:guid}")]
    [ProducesResponseType<SportEventDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Respond(Guid eventId, Guid memberId, RespondSportEventRequest request, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await sportEventsService.RespondAsync(userId, IsAdmin, eventId, memberId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }
}
