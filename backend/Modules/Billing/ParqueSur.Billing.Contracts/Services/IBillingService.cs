using ParqueSur.Billing.Contracts.Dtos;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Billing.Contracts.Services;

/// <summary>Cuotas mensuales, pagos y deuda. El titular ve su estado de cuenta; cuotas y pagos los gestiona un Admin.</summary>
public interface IBillingService
{
    /// <summary>Estado de cuenta de la afiliación del usuario (solo el titular: es quien paga).</summary>
    Task<OperationResult<AccountDto>> GetMyAccountAsync(Guid userId, CancellationToken cancellationToken);

    Task<OperationResult<AccountDto>> GetAccountAsync(Guid membershipId, CancellationToken cancellationToken);

    Task<OperationResult<AccountDto>> CreateChargeAsync(
        Guid adminUserId, Guid membershipId, CreateChargeRequest request, CancellationToken cancellationToken);

    Task<OperationResult<AccountDto>> VoidChargeAsync(Guid adminUserId, Guid chargeId, VoidRequest request, CancellationToken cancellationToken);

    Task<OperationResult<AccountDto>> RegisterPaymentAsync(
        Guid adminUserId, Guid membershipId, RegisterPaymentRequest request, CancellationToken cancellationToken);

    Task<OperationResult<AccountDto>> VoidPaymentAsync(Guid adminUserId, Guid paymentId, VoidRequest request, CancellationToken cancellationToken);

    /// <param name="search">Nombre o email del titular.</param>
    Task<OperationResult<PagedResult<DebtorDto>>> SearchDebtorsAsync(
        string? search, int minOverdueCount, int page, int pageSize, CancellationToken cancellationToken);

    /// <summary>Los deudores con los mismos filtros, sin paginar (para exportar).</summary>
    Task<OperationResult<IReadOnlyList<DebtorDto>>> ExportDebtorsAsync(
        string? search, int minOverdueCount, CancellationToken cancellationToken);

    Task<OperationResult<BillingStatsDto>> GetStatsAsync(CancellationToken cancellationToken);
}
