using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParqueSur.API.Export;
using ParqueSur.API.Extensions;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Shared.Time;
using ParqueSur.Users.Contracts.Authorization;

namespace ParqueSur.API.Controllers;

/// <summary>
/// Inscripciones a deportes. Viven dentro de las afiliaciones, así que sus rutas cuelgan de <c>api/Memberships</c>:
/// <c>me/…</c> para la autogestión (quedan pendientes) y <c>{membershipId}/…</c> para la administración (nacen activas).
/// El listado y los conteos de administración están en <c>api/Enrollments</c>. Las escrituras devuelven la afiliación.
/// </summary>
[ApiController]
[Authorize]
[Route("api")]
public class EnrollmentsController(IEnrollmentsService enrollmentsService) : ControllerBase
{
    // --- Autogestión -------------------------------------------------------------------------------

    /// <summary>El titular inscribe a cualquier miembro de su grupo; cada socio con cuenta, a sí mismo.</summary>
    [HttpPost("Memberships/me/members/{memberId:guid}/enrollments")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> EnrollMyMember(Guid memberId, [FromBody] EnrollRequest request, CancellationToken cancellationToken) =>
        ForCurrentUser(userId => enrollmentsService.EnrollMyMemberAsync(userId, memberId, request, cancellationToken));

    /// <summary>Baja del deporte o retiro de la solicitud pendiente.</summary>
    [HttpDelete("Memberships/me/enrollments/{enrollmentId:guid}")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> EndMyEnrollment(Guid enrollmentId, CancellationToken cancellationToken) =>
        ForCurrentUser(userId => enrollmentsService.EndMyEnrollmentAsync(userId, enrollmentId, cancellationToken));

    // --- Administración ----------------------------------------------------------------------------

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("Memberships/{membershipId:guid}/members/{memberId:guid}/enrollments")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Enroll(Guid membershipId, Guid memberId, [FromBody] EnrollRequest request, CancellationToken cancellationToken) =>
        ForCurrentUser(adminUserId => enrollmentsService.EnrollAsync(membershipId, memberId, adminUserId, request, cancellationToken));

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("Memberships/{membershipId:guid}/enrollments/{enrollmentId:guid}/approve")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Approve(Guid membershipId, Guid enrollmentId, CancellationToken cancellationToken) =>
        ForCurrentUser(adminUserId => enrollmentsService.ApproveAsync(membershipId, enrollmentId, adminUserId, cancellationToken));

    [Authorize(Policy = Policies.Staff)]
    [HttpPost("Memberships/{membershipId:guid}/enrollments/{enrollmentId:guid}/reject")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Reject(Guid membershipId, Guid enrollmentId, [FromBody] RejectEnrollmentRequest request, CancellationToken cancellationToken) =>
        ForCurrentUser(adminUserId => enrollmentsService.RejectAsync(membershipId, enrollmentId, adminUserId, request, cancellationToken));

    /// <summary>Pasa la inscripción a otra categoría del mismo deporte (valida género y edad).</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpPut("Memberships/{membershipId:guid}/enrollments/{enrollmentId:guid}/category")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeCategory(
        Guid membershipId, Guid enrollmentId, [FromBody] ChangeEnrollmentCategoryRequest request, CancellationToken cancellationToken) =>
        Respond(await enrollmentsService.ChangeCategoryAsync(membershipId, enrollmentId, request, cancellationToken));

    /// <summary>El club deja de cobrar el arancel del deporte (desde la próxima cuota que se genere).</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpPost("Memberships/{membershipId:guid}/enrollments/{enrollmentId:guid}/bonify")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Bonify(Guid membershipId, Guid enrollmentId, CancellationToken cancellationToken) =>
        ForCurrentUser(adminUserId => enrollmentsService.BonifyAsync(membershipId, enrollmentId, adminUserId, cancellationToken));

    /// <summary>El arancel del deporte vuelve a cobrarse (desde la próxima cuota que se genere).</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpPost("Memberships/{membershipId:guid}/enrollments/{enrollmentId:guid}/unbonify")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> RemoveBonification(Guid membershipId, Guid enrollmentId, CancellationToken cancellationToken) =>
        ForCurrentUser(adminUserId => enrollmentsService.RemoveBonificationAsync(membershipId, enrollmentId, adminUserId, cancellationToken));

    [Authorize(Policy = Policies.Staff)]
    [HttpDelete("Memberships/{membershipId:guid}/enrollments/{enrollmentId:guid}")]
    [ProducesResponseType<MembershipDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> End(Guid membershipId, Guid enrollmentId, CancellationToken cancellationToken) =>
        Respond(await enrollmentsService.EndAsync(membershipId, enrollmentId, cancellationToken));

    /// <summary>Listado paginado de inscripciones (más recientes primero), por estado y deporte.</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpGet("Enrollments")]
    [ProducesResponseType<PagedResult<EnrollmentSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] EnrollmentStatus? status,
        [FromQuery] Guid? sportId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await enrollmentsService.SearchAsync(status, sportId, page, pageSize, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Las inscripciones del listado con los mismos filtros, todas (hasta 10.000), como planilla de Excel.</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpGet("Enrollments/export")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, ExcelExport.ContentType)]
    public async Task<IActionResult> Export(
        [FromQuery] EnrollmentStatus? status,
        [FromQuery] Guid? sportId,
        [FromServices] ClubClock clock,
        CancellationToken cancellationToken = default)
    {
        var result = await enrollmentsService.ExportAsync(status, sportId, cancellationToken);
        return result.IsSuccess
            ? ExcelExport.File("inscripciones", "Inscripciones", ClubExports.Enrollments, result.Value!, clock.Today)
            : this.ToProblem(result);
    }

    /// <summary>Inscriptos vivos (activos y pendientes) por categoría de un deporte.</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpGet("Enrollments/counts")]
    [ProducesResponseType<IReadOnlyList<CategoryEnrollmentCountDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Counts([FromQuery] Guid sportId, CancellationToken cancellationToken)
    {
        var result = await enrollmentsService.GetCountsAsync(sportId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Inscriptos (activos y pendientes) por deporte y categoría, para el panel de administración.</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpGet("Enrollments/stats")]
    [ProducesResponseType<IReadOnlyList<SportEnrollmentStatsDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Stats(CancellationToken cancellationToken)
    {
        var result = await enrollmentsService.GetStatsAsync(cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    private async Task<IActionResult> ForCurrentUser(Func<Guid, Task<OperationResult<MembershipDto>>> operation)
    {
        if (!User.TryGetUserId(out var userId))
            return Unauthorized();

        return Respond(await operation(userId));
    }

    private IActionResult Respond(OperationResult<MembershipDto> result) =>
        result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
}
