using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParqueSur.API.Export;
using ParqueSur.API.Extensions;
using ParqueSur.Billing.Contracts.Dtos;
using ParqueSur.Billing.Contracts.Services;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.Time;
using ParqueSur.Users.Contracts.Authorization;

namespace ParqueSur.API.Controllers;

/// <summary>
/// Cuotas mensuales, pagos y deuda. El titular ve el estado de cuenta de su afiliación; cuotas y pagos los gestiona un
/// Admin (no hay pago online).
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
public class BillingController(IBillingService billingService) : ControllerBase
{
    /// <summary>Estado de cuenta de la afiliación del usuario (solo el titular).</summary>
    [HttpGet("me")]
    [ProducesResponseType<AccountDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyAccount(CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await billingService.GetMyAccountAsync(userId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Resumen del mes en curso: facturado, cobrado, pendiente y deuda.</summary>
    [HttpGet("stats")]
    [Authorize(Policy = Policies.Staff)]
    [ProducesResponseType<BillingStatsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStats(CancellationToken cancellationToken)
    {
        var result = await billingService.GetStatsAsync(cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Afiliaciones con cuotas vencidas sin pagar (las más atrasadas primero).</summary>
    [HttpGet("debtors")]
    [Authorize(Policy = Policies.Staff)]
    [ProducesResponseType<PagedResult<DebtorDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchDebtors(
        [FromQuery] string? search,
        [FromQuery] int minOverdue = 1,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await billingService.SearchDebtorsAsync(search, minOverdue, page, pageSize, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Los deudores con los mismos filtros, todos (hasta 10.000), como planilla de Excel.</summary>
    [HttpGet("debtors/export")]
    [Authorize(Policy = Policies.Staff)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, ExcelExport.ContentType)]
    public async Task<IActionResult> ExportDebtors(
        [FromQuery] string? search,
        [FromServices] ClubClock clock,
        [FromQuery] int minOverdue = 1,
        CancellationToken cancellationToken = default)
    {
        var result = await billingService.ExportDebtorsAsync(search, minOverdue, cancellationToken);
        return result.IsSuccess
            ? ExcelExport.File("deudores", "Deudores", ClubExports.Debtors, result.Value!, clock.Today)
            : this.ToProblem(result);
    }

    [HttpGet("memberships/{membershipId:guid}")]
    [Authorize(Policy = Policies.Staff)]
    [ProducesResponseType<AccountDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAccount(Guid membershipId, CancellationToken cancellationToken)
    {
        var result = await billingService.GetAccountAsync(membershipId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Genera a mano la cuota de un mes (p. ej. de una afiliación que se activó a mitad de mes).</summary>
    [HttpPost("memberships/{membershipId:guid}/charges")]
    [Authorize(Policy = Policies.Staff)]
    [ProducesResponseType<AccountDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateCharge(Guid membershipId, CreateChargeRequest request, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await billingService.CreateChargeAsync(userId, membershipId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Registra un pago: se aplica a las cuotas más viejas primero y avisa al titular.</summary>
    [HttpPost("memberships/{membershipId:guid}/payments")]
    [Authorize(Policy = Policies.Staff)]
    [ProducesResponseType<AccountDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RegisterPayment(Guid membershipId, RegisterPaymentRequest request, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await billingService.RegisterPaymentAsync(userId, membershipId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Anula una cuota sin pagos aplicados (queda con el motivo).</summary>
    [HttpPost("charges/{chargeId:guid}/void")]
    [Authorize(Policy = Policies.Staff)]
    [ProducesResponseType<AccountDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> VoidCharge(Guid chargeId, VoidRequest request, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await billingService.VoidChargeAsync(userId, chargeId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    /// <summary>Anula un pago: lo aplicado vuelve a deberse.</summary>
    [HttpPost("payments/{paymentId:guid}/void")]
    [Authorize(Policy = Policies.Staff)]
    [ProducesResponseType<AccountDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> VoidPayment(Guid paymentId, VoidRequest request, CancellationToken cancellationToken)
    {
        if (!User.TryGetUserId(out var userId)) return Unauthorized();
        var result = await billingService.VoidPaymentAsync(userId, paymentId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }
}
