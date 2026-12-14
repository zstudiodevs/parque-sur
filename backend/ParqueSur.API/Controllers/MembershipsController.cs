using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParqueSur.API.Export;
using ParqueSur.API.Extensions;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Shared.Time;
using ParqueSur.Users.Contracts.Authorization;

namespace ParqueSur.API.Controllers;

/// <summary>
/// Afiliaciones. Rutas <c>me</c>: autogestión del usuario sobre su propia afiliación (las altas quedan pendientes).
/// El resto: administración (Admin; lo que da de alta nace aprobado).
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
public class MembershipsController(IMembershipsService membershipsService) : ControllerBase
{
    // --- Autogestión -------------------------------------------------------------------------------

    /// <summary>La afiliación viva del usuario o, si no tiene, la última en la que fue titular. 404 si nunca tuvo.</summary>
    [HttpGet("me")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetMine(CancellationToken cancellationToken) =>
        ForCurrentUser(userId => membershipsService.GetMyMembershipAsync(userId, cancellationToken));

    [HttpPost("me")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> RequestMembership([FromBody] RequestMembershipRequest request, CancellationToken cancellationToken) =>
        ForCurrentUser(userId => membershipsService.RequestMembershipAsync(userId, request, cancellationToken));

    [HttpPost("me/withdraw")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> WithdrawMine(CancellationToken cancellationToken) =>
        ForCurrentUser(userId => membershipsService.WithdrawMyMembershipAsync(userId, cancellationToken));

    /// <summary>Suma al grupo familiar a un usuario registrado, por el email de su cuenta.</summary>
    [HttpPost("me/members/account")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> AddMyMemberWithAccount([FromBody] AddMemberWithAccountRequest request, CancellationToken cancellationToken) =>
        ForCurrentUser(userId => membershipsService.AddMyMemberWithAccountAsync(userId, request, cancellationToken));

    [HttpPost("me/members/minor")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> AddMyMinor([FromBody] AddMinorRequest request, CancellationToken cancellationToken) =>
        ForCurrentUser(userId => membershipsService.AddMyMinorAsync(userId, request, cancellationToken));

    [HttpDelete("me/members/{memberId:guid}")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> RemoveMyMember(Guid memberId, CancellationToken cancellationToken) =>
        ForCurrentUser(userId => membershipsService.RemoveMyMemberAsync(userId, memberId, cancellationToken));

    // --- Administración ----------------------------------------------------------------------------

    /// <summary>
    /// Listado paginado (más recientes primero). <c>search</c> busca en nombre/email de los socios;
    /// <c>pendingMembers</c> deja solo las que tienen miembros pendientes de aprobación; <c>gender</c>, las que tienen
    /// algún miembro de ese género; <c>planId</c>, las de ese plan.
    /// </summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpGet]
    [ProducesResponseType<PagedResult<MembershipSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] MembershipStatus? status,
        [FromQuery] bool pendingMembers,
        [FromQuery] string? search,
        [FromQuery] Gender? gender,
        [FromQuery] Guid? planId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await membershipsService.SearchAsync(
            new MembershipSearchFilter(status, pendingMembers, search, gender, planId), page, pageSize, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>
    /// Las afiliaciones del listado con los mismos filtros, todas (hasta 10.000), como planilla de Excel: titular con
    /// su contacto, plan, estado, integrantes y pendientes.
    /// </summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpGet("export")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, ExcelExport.ContentType)]
    public async Task<IActionResult> Export(
        [FromQuery] MembershipStatus? status,
        [FromQuery] bool pendingMembers,
        [FromQuery] string? search,
        [FromQuery] Gender? gender,
        [FromQuery] Guid? planId,
        [FromServices] ClubClock clock,
        CancellationToken cancellationToken = default)
    {
        var result = await membershipsService.ExportAsync(
            new MembershipSearchFilter(status, pendingMembers, search, gender, planId), cancellationToken);
        return result.IsSuccess
            ? ExcelExport.File("afiliaciones", "Afiliaciones", ClubExports.Memberships, result.Value!, clock.Today)
            : this.ToProblem(result);
    }

    /// <summary>Cifras del club para el panel de administración (socios y afiliaciones activas).</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpGet("stats")]
    [ProducesResponseType<MembershipStatsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Stats(CancellationToken cancellationToken)
    {
        var result = await membershipsService.GetStatsAsync(cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Ingreso mensual estimado con las cuotas vigentes (cuota social + aranceles). No refleja pagos.</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpGet("stats/revenue")]
    [ProducesResponseType<RevenueStatsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Revenue(CancellationToken cancellationToken)
    {
        var result = await membershipsService.GetRevenueAsync(cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Socios activos por plan, género y franja de edad, y menores sin cuenta.</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpGet("stats/composition")]
    [ProducesResponseType<CompositionStatsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Composition(CancellationToken cancellationToken)
    {
        var result = await membershipsService.GetCompositionAsync(cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Avisos: menores sin cuenta que cumplen 15 e inscripciones cuya categoría no corresponde el año que viene.</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpGet("stats/alerts")]
    [ProducesResponseType<AlertsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Alerts(CancellationToken cancellationToken)
    {
        var result = await membershipsService.GetAlertsAsync(cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Altas, bajas y aprobaciones por mes (el actual incluido, hasta 24) y tiempo medio de aprobación.</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpGet("stats/trends")]
    [ProducesResponseType<TrendsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Trends([FromQuery] int months = 6, CancellationToken cancellationToken = default)
    {
        var result = await membershipsService.GetTrendsAsync(months, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [Authorize(Policy = Policies.Staff)]
    [HttpGet("{membershipId:guid}")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Get(Guid membershipId, CancellationToken cancellationToken) =>
        Respond(membershipsService.GetAsync(membershipId, cancellationToken));

    /// <summary>Alta en ventanilla para el usuario con ese email: nace aprobada.</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpPost]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateMembershipRequest request, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var adminUserId))
            return Unauthorized();

        var result = await membershipsService.CreateAsync(adminUserId, request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { membershipId = result.Value!.Id }, result.Value)
            : this.ToProblem(result);
    }

    /// <summary>Aprueba la solicitud (y sus miembros pendientes), opcionalmente con otro plan.</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{membershipId:guid}/approve")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Approve(Guid membershipId, [FromBody] ApproveMembershipRequest request, CancellationToken cancellationToken) =>
        ForCurrentUser(adminUserId => membershipsService.ApproveAsync(membershipId, adminUserId, request, cancellationToken));

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{membershipId:guid}/reject")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Reject(Guid membershipId, [FromBody] RejectMembershipRequest request, CancellationToken cancellationToken) =>
        ForCurrentUser(adminUserId => membershipsService.RejectAsync(membershipId, adminUserId, request, cancellationToken));

    /// <summary>Cambia el plan (p. ej. a uno bonificado). Las cuotas ya emitidas no cambian.</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpPut("{membershipId:guid}/plan")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> ChangePlan(Guid membershipId, [FromBody] ChangePlanRequest request, CancellationToken cancellationToken) =>
        ForCurrentUser(adminUserId => membershipsService.ChangePlanAsync(membershipId, adminUserId, request, cancellationToken));

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{membershipId:guid}/suspend")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Suspend(Guid membershipId, CancellationToken cancellationToken) =>
        Respond(membershipsService.SuspendAsync(membershipId, cancellationToken));

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{membershipId:guid}/reactivate")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Reactivate(Guid membershipId, CancellationToken cancellationToken) =>
        Respond(membershipsService.ReactivateAsync(membershipId, cancellationToken));

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{membershipId:guid}/cancel")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Cancel(Guid membershipId, CancellationToken cancellationToken) =>
        Respond(membershipsService.CancelAsync(membershipId, cancellationToken));

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{membershipId:guid}/members/account")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> AddMemberWithAccount(Guid membershipId, [FromBody] AddMemberWithAccountRequest request, CancellationToken cancellationToken) =>
        Respond(membershipsService.AddMemberWithAccountAsync(membershipId, request, cancellationToken));

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{membershipId:guid}/members/minor")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> AddMinor(Guid membershipId, [FromBody] AddMinorRequest request, CancellationToken cancellationToken) =>
        Respond(membershipsService.AddMinorAsync(membershipId, request, cancellationToken));

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{membershipId:guid}/members/{memberId:guid}/approve")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> ApproveMember(Guid membershipId, Guid memberId, CancellationToken cancellationToken) =>
        Respond(membershipsService.ApproveMemberAsync(membershipId, memberId, cancellationToken));

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("{membershipId:guid}/members/{memberId:guid}/reject")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> RejectMember(Guid membershipId, Guid memberId, CancellationToken cancellationToken) =>
        Respond(membershipsService.RejectMemberAsync(membershipId, memberId, cancellationToken));

    [Authorize(Policy = Policies.Staff)]
    [HttpDelete("{membershipId:guid}/members/{memberId:guid}")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> RemoveMember(Guid membershipId, Guid memberId, CancellationToken cancellationToken) =>
        Respond(membershipsService.RemoveMemberAsync(membershipId, memberId, cancellationToken));

    private async Task<IActionResult> ForCurrentUser(Func<Guid, Task<OperationResult<MembershipDto>>> operation)
    {
        if (!User.TryGetUserId(out var userId))
            return Unauthorized();

        return await Respond(operation(userId));
    }

    private async Task<IActionResult> Respond(Task<OperationResult<MembershipDto>> operation)
    {
        var result = await operation;
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }
}
