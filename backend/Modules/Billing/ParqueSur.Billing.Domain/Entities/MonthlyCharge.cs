using ParqueSur.Billing.Contracts.Enums;
using ParqueSur.Billing.Domain.Constants;
using ParqueSur.Billing.Domain.Exceptions;

namespace ParqueSur.Billing.Domain.Entities;

/// <summary>
/// La cuota de un mes de una afiliación (de Members: aquí solo su Id y el de su titular). Guarda una foto del detalle
/// (<see cref="ChargeLine"/>) al generarse: si después cambian las cuotas o las inscripciones, la cuota emitida no cambia.
/// Vence el día <see cref="BillingConstants.DueDay"/> del mes. Los pagos se le aplican con <see cref="Apply"/>.
/// </summary>
internal class MonthlyCharge
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid MembershipId { get; private set; }
    public Guid HolderUserId { get; private set; }

    /// <summary>Primer día del mes.</summary>
    public DateOnly Month { get; private set; }

    public DateOnly DueDate { get; private set; }
    public decimal Total { get; private set; }
    public decimal PaidAmount { get; private set; }
    public ChargeStatus Status { get; private set; }

    /// <summary>Admin que la generó a mano; null si la generó el proceso mensual.</summary>
    public Guid? CreatedByUserId { get; private set; }

    public string? VoidReason { get; private set; }
    public DateTime? VoidedAt { get; private set; }
    public Guid? VoidedByUserId { get; private set; }

    /// <summary>Cuándo se le avisó al titular (aviso de cuota); null si todavía no.</summary>
    public DateTime? ReminderSentAt { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private readonly List<ChargeLine> lines = [];
    public IReadOnlyCollection<ChargeLine> Lines => lines;

    private MonthlyCharge() { }

    /// <param name="month">Primer día del mes.</param>
    internal static MonthlyCharge Create(
        Guid membershipId, Guid holderUserId, DateOnly month, IEnumerable<(ChargeLineKind Kind, string Description, decimal Amount)> lines,
        Guid? createdByUserId)
    {
        if (month.Day != 1)
            throw new BillingMonthInvalidException(month);

        var charge = new MonthlyCharge
        {
            MembershipId = membershipId,
            HolderUserId = holderUserId,
            Month = month,
            DueDate = month.AddDays(BillingConstants.DueDay - 1),
            CreatedByUserId = createdByUserId,
        };
        charge.lines.AddRange(lines.Select((l, i) => ChargeLine.Create(charge.Id, i, l.Kind, l.Description, l.Amount)));
        charge.Total = charge.lines.Sum(l => l.Amount);
        charge.UpdateStatus();
        return charge;
    }

    /// <summary>Lo que falta pagar (0 si está anulada).</summary>
    public decimal Balance => Status == ChargeStatus.Voided ? 0 : Total - PaidAmount;

    /// <summary>Venció y le falta pagar.</summary>
    public bool IsOverdueOn(DateOnly today) => Balance > 0 && DueDate < today;

    /// <summary>Aplica hasta <paramref name="amount"/> a lo que falta pagar y devuelve cuánto aplicó.</summary>
    internal decimal Apply(decimal amount)
    {
        if (Status == ChargeStatus.Voided)
            throw new ChargeVoidedException(Id);

        var applied = Math.Min(amount, Balance);
        PaidAmount += applied;
        UpdateStatus();
        return applied;
    }

    /// <summary>Deshace lo aplicado por un pago que se anuló.</summary>
    internal void Revert(decimal amount)
    {
        PaidAmount = Math.Max(0, PaidAmount - amount);
        UpdateStatus();
    }

    internal void Void(string reason, Guid userId, DateTime now)
    {
        if (Status == ChargeStatus.Voided)
            throw new ChargeVoidedException(Id);
        if (PaidAmount > 0)
            throw new ChargeHasPaymentsException(Id);

        VoidReason = Reasons.Require(reason);
        VoidedAt = now;
        VoidedByUserId = userId;
        Status = ChargeStatus.Voided;
    }

    internal void MarkReminded(DateTime now) => ReminderSentAt = now;

    private void UpdateStatus() =>
        Status = PaidAmount >= Total ? ChargeStatus.Paid : PaidAmount > 0 ? ChargeStatus.PartiallyPaid : ChargeStatus.Pending;
}
