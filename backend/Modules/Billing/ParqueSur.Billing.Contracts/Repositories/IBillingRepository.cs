using ParqueSur.Billing.Contracts.Dtos;
using ParqueSur.Shared.Pagination;

namespace ParqueSur.Billing.Contracts.Repositories;

/// <summary>
/// Cuotas mensuales y pagos de las afiliaciones (de Members: aquí solo sus Ids). Las escrituras devuelven el Id de la
/// afiliación afectada para que el servicio arme su estado de cuenta.
/// </summary>
public interface IBillingRepository
{
    Task<AccountDataDto> GetAccount(Guid membershipId, CancellationToken cancellationToken);

    /// <summary>Si ya se generaron las cuotas del mes (<paramref name="month"/>: primer día del mes).</summary>
    Task<bool> IsPeriodGenerated(DateOnly month, CancellationToken cancellationToken);

    /// <summary>
    /// Genera las cuotas del mes y lo marca como generado, todo junto. Omite las afiliaciones que ya tienen la cuota de ese
    /// mes (p. ej. generada a mano). Devuelve cuántas creó (0 si el mes ya estaba generado).
    /// </summary>
    Task<int> GeneratePeriod(DateOnly month, IReadOnlyList<NewChargeDto> charges, CancellationToken cancellationToken);

    /// <summary>Cuota de un mes generada a mano por un Admin (409 si la afiliación ya la tiene).</summary>
    Task<Guid> CreateCharge(DateOnly month, NewChargeDto charge, Guid createdByUserId, CancellationToken cancellationToken);

    Task<Guid> VoidCharge(Guid chargeId, string reason, Guid userId, CancellationToken cancellationToken);

    /// <summary>Registra el pago y lo aplica a las cuotas con saldo, de la más vieja a la más nueva. Devuelve el Id del pago.</summary>
    Task<Guid> RegisterPayment(Guid membershipId, RegisterPaymentRequest request, Guid userId, CancellationToken cancellationToken);

    Task<Guid> VoidPayment(Guid paymentId, string reason, Guid userId, CancellationToken cancellationToken);

    /// <param name="minOverdueCount">Mínimo de cuotas vencidas sin pagar (1 o más).</param>
    /// <param name="holderUserIds">Titulares cuyo nombre o email coincide con la búsqueda (resueltos en Users).</param>
    Task<PagedResult<DebtorDataDto>> SearchDebtors(
        int minOverdueCount, IReadOnlyCollection<Guid>? holderUserIds, int page, int pageSize, CancellationToken cancellationToken);

    Task<BillingStatsDto> GetStats(CancellationToken cancellationToken);

    /// <summary>
    /// Las cuotas de <paramref name="month"/> con saldo que todavía no se avisaron ni vencieron (al <paramref name="today"/>),
    /// cada una con las cuotas anteriores de su afiliación que siguen con saldo.
    /// </summary>
    Task<IReadOnlyList<DuesReminderDto>> GetDueReminders(DateOnly month, DateOnly today, CancellationToken cancellationToken);

    /// <summary>Marca las cuotas como avisadas: no se vuelven a avisar aunque se reinicie la API.</summary>
    Task MarkReminded(IReadOnlyCollection<Guid> chargeIds, CancellationToken cancellationToken);
}
