using ParqueSur.Sports.Domain.Constants;
using ParqueSur.Sports.Domain.Exceptions;

namespace ParqueSur.Sports.Domain.Entities;

/// <summary>Monto mensual que un deporte suma a la cuota social desde <see cref="ValidFrom"/>. Inmutable: el historial no se reescribe.</summary>
internal class SportFee
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid SportId { get; private set; }
    public decimal Amount { get; private set; }
    public DateOnly ValidFrom { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    private SportFee() { }
    internal static SportFee Create(Guid sportId, decimal amount, DateOnly validFrom)
    {
        if (amount < 0)
            throw new SportFeeAmountNegativeException(amount);
        if (decimal.Round(amount, SportFeeConstants.AmountScale) != amount)
            throw new SportFeeAmountPrecisionException(amount);

        return new SportFee
        {
            SportId = sportId,
            Amount = amount,
            ValidFrom = validFrom,
        };
    }
}
