using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Billing.Persistence.Exceptions;

internal class ChargeNotFoundException(Guid value)
    : NotFoundException($"Charge '{value}' was not found.")
{
    public Guid Value { get; } = value;
}

internal class PaymentNotFoundException(Guid value)
    : NotFoundException($"Payment '{value}' was not found.")
{
    public Guid Value { get; } = value;
}

/// <summary>La afiliación ya tiene la cuota de ese mes (sin anular).</summary>
internal class ChargeAlreadyExistsException(DateOnly month)
    : ConflictException($"The membership already has the charge of {month:yyyy-MM}.")
{
    public DateOnly Value { get; } = month;
}
