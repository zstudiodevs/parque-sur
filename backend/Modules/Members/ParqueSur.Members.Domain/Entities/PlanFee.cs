using ParqueSur.Members.Domain.Constants;
using ParqueSur.Members.Domain.Exceptions;

namespace ParqueSur.Members.Domain.Entities;

/// <summary>Cuota social mensual de un plan desde <see cref="ValidFrom"/>. Inmutable: el historial no se reescribe.</summary>
internal class PlanFee
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PlanId { get; private set; }
    public decimal Amount { get; private set; }
    public DateOnly ValidFrom { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    private PlanFee() { }
    internal static PlanFee Create(Guid planId, decimal amount, DateOnly validFrom)
    {
        if (amount < 0)
            throw new PlanFeeAmountNegativeException(amount);
        if (decimal.Round(amount, PlanConstants.FeeAmountScale) != amount)
            throw new PlanFeeAmountPrecisionException(amount);

        return new PlanFee
        {
            PlanId = planId,
            Amount = amount,
            ValidFrom = validFrom,
        };
    }
}
