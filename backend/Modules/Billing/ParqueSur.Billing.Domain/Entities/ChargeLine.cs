using ParqueSur.Billing.Contracts.Enums;
using ParqueSur.Billing.Domain.Constants;
using ParqueSur.Billing.Domain.Exceptions;

namespace ParqueSur.Billing.Domain.Entities;

/// <summary>
/// Un renglón de la cuota ("Cuota social · Grupo familiar", "Hockey sobre césped · Lucía Pérez"), con el monto vigente
/// al generarla. Se crea solo a través de <see cref="MonthlyCharge"/>.
/// </summary>
internal class ChargeLine
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ChargeId { get; private set; }

    /// <summary>Orden en el detalle (la cuota del plan primero).</summary>
    public int Position { get; private set; }

    public ChargeLineKind Kind { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }

    private ChargeLine() { }

    internal static ChargeLine Create(Guid chargeId, int position, ChargeLineKind kind, string description, decimal amount)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new ChargeLineDescriptionNullOrEmptyException(description);
        description = description.Trim();
        if (description.Length > BillingConstants.LineDescriptionMaxLength)
            throw new ChargeLineDescriptionMaxLengthException(description);
        if (amount < 0)
            throw new ChargeLineAmountNegativeException(amount);
        Amounts.EnsurePrecision(amount);

        return new ChargeLine { ChargeId = chargeId, Position = position, Kind = kind, Description = description, Amount = amount };
    }
}
