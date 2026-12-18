using ParqueSur.Billing.Contracts.Enums;
using ParqueSur.Billing.Domain.Constants;
using ParqueSur.Billing.Domain.Exceptions;
using ParqueSur.Shared.Text;

namespace ParqueSur.Billing.Domain.Entities;

/// <summary>
/// Un pago de una afiliación, registrado por un Admin (no hay pago online). Se aplica a las cuotas con saldo de la más
/// vieja a la más nueva (<see cref="PaymentAllocation"/>) y no puede superar lo que se debe: no hay saldo a favor. No se
/// borra: se anula con motivo y deja de contar.
/// </summary>
internal class Payment
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid MembershipId { get; private set; }
    public decimal Amount { get; private set; }
    public DateOnly PaidOn { get; private set; }
    public PaymentMethod Method { get; private set; }
    public string? Note { get; private set; }
    public PaymentStatus Status { get; private set; }
    public Guid RegisteredByUserId { get; private set; }
    public DateTime RegisteredAt { get; private set; }
    public string? VoidReason { get; private set; }
    public DateTime? VoidedAt { get; private set; }
    public Guid? VoidedByUserId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private readonly List<PaymentAllocation> allocations = [];
    public IReadOnlyCollection<PaymentAllocation> Allocations => allocations;

    private Payment() { }

    /// <param name="charges">Las cuotas de la afiliación (las de otras se ignoran).</param>
    internal static Payment Register(
        Guid membershipId, decimal amount, PaymentMethod method, DateOnly paidOn, string? note, Guid registeredByUserId,
        IEnumerable<MonthlyCharge> charges, DateOnly today, DateTime now)
    {
        if (amount <= 0)
            throw new PaymentAmountNotPositiveException(amount);
        Amounts.EnsurePrecision(amount);
        if (!Enum.IsDefined(method))
            throw new PaymentMethodInvalidException(method);
        if (paidOn > today)
            throw new PaymentDateInFutureException(paidOn);
        note = TextRules.FreeText(note);
        if (note.Length > BillingConstants.NoteMaxLength)
            throw new PaymentNoteMaxLengthException(note);

        var open = charges
            .Where(c => c.MembershipId == membershipId && c.Balance > 0)
            .OrderBy(c => c.Month)
            .ToList();
        var balance = open.Sum(c => c.Balance);
        if (amount > balance)
            throw new PaymentExceedsBalanceException(amount, balance);

        var payment = new Payment
        {
            MembershipId = membershipId,
            Amount = amount,
            Method = method,
            PaidOn = paidOn,
            Note = note.Length == 0 ? null : note,
            Status = PaymentStatus.Active,
            RegisteredByUserId = registeredByUserId,
            RegisteredAt = now,
        };

        // De la cuota más vieja a la más nueva
        var left = amount;
        foreach (var charge in open)
        {
            if (left == 0)
                break;
            var applied = charge.Apply(left);
            payment.allocations.Add(PaymentAllocation.Create(payment.Id, charge.Id, applied));
            left -= applied;
        }
        return payment;
    }

    /// <summary>Anula el pago y devuelve lo aplicado a cada cuota (<paramref name="charges"/>: las de sus aplicaciones).</summary>
    internal void Void(string reason, Guid userId, IEnumerable<MonthlyCharge> charges, DateTime now)
    {
        if (Status == PaymentStatus.Voided)
            throw new PaymentAlreadyVoidedException(Id);

        VoidReason = Reasons.Require(reason);
        var byId = charges.ToDictionary(c => c.Id);
        foreach (var allocation in allocations)
            if (byId.TryGetValue(allocation.ChargeId, out var charge))
                charge.Revert(allocation.Amount);

        Status = PaymentStatus.Voided;
        VoidedAt = now;
        VoidedByUserId = userId;
    }
}

/// <summary>Cuánto de un pago se aplicó a una cuota. Se crea solo a través de <see cref="Payment"/>.</summary>
internal class PaymentAllocation
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PaymentId { get; private set; }
    public Guid ChargeId { get; private set; }
    public decimal Amount { get; private set; }

    private PaymentAllocation() { }

    internal static PaymentAllocation Create(Guid paymentId, Guid chargeId, decimal amount) =>
        new() { PaymentId = paymentId, ChargeId = chargeId, Amount = amount };
}
