using ParqueSur.Billing.Contracts.Enums;
using ParqueSur.Billing.Domain.Constants;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Billing.Domain.Exceptions;

/// <summary>Un mes de facturación es el primer día del mes.</summary>
internal class BillingMonthInvalidException(DateOnly value)
    : DomainException($"A billing month must be the first day of a month. Provided value: {value:yyyy-MM-dd}")
{
    public DateOnly Value { get; } = value;
}

internal class ChargeLineAmountNegativeException(decimal value)
    : DomainException($"The amount cannot be negative. Provided value: {value}")
{
    public decimal Value { get; } = value;
}

internal class ChargeLineDescriptionNullOrEmptyException(string? value)
    : DomainException("The description cannot be null or empty.")
{
    public string? Value { get; } = value;
}

internal class ChargeLineDescriptionMaxLengthException(string value)
    : DomainException($"The description must have at most {BillingConstants.LineDescriptionMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}

/// <summary>Los montos van en pesos con hasta 2 decimales.</summary>
internal class AmountPrecisionException(decimal value)
    : DomainException($"The amount must have at most {BillingConstants.AmountScale} decimals. Provided value: {value}")
{
    public decimal Value { get; } = value;
}

/// <summary>A una cuota anulada no se le aplican pagos ni se vuelve a anular.</summary>
internal class ChargeVoidedException(Guid value)
    : DomainException($"Charge '{value}' is voided.")
{
    public Guid Value { get; } = value;
}

/// <summary>Una cuota con pagos aplicados no se anula: primero hay que anular esos pagos.</summary>
internal class ChargeHasPaymentsException(Guid value)
    : DomainException($"Charge '{value}' has payments applied. Void them first.")
{
    public Guid Value { get; } = value;
}

internal class VoidReasonNullOrEmptyException(string? value)
    : DomainException("The reason cannot be null or empty.")
{
    public string? Value { get; } = value;
}

internal class VoidReasonMaxLengthException(string value)
    : DomainException($"The reason must have at most {BillingConstants.VoidReasonMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}

internal class PaymentAmountNotPositiveException(decimal value)
    : DomainException($"The payment amount must be greater than zero. Provided value: {value}")
{
    public decimal Value { get; } = value;
}

internal class PaymentDateInFutureException(DateOnly value)
    : DomainException($"The payment date cannot be in the future. Provided value: {value:yyyy-MM-dd}")
{
    public DateOnly Value { get; } = value;
}

internal class PaymentMethodInvalidException(PaymentMethod value)
    : DomainException($"The payment method is not valid. Provided value: {value}")
{
    public PaymentMethod Value { get; } = value;
}

internal class PaymentNoteMaxLengthException(string value)
    : DomainException($"The note must have at most {BillingConstants.NoteMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}

/// <summary>No hay saldo a favor: un pago no puede superar lo que falta pagar de las cuotas generadas.</summary>
internal class PaymentExceedsBalanceException(decimal value, decimal balance)
    : DomainException($"The payment ({value}) exceeds the balance due ({balance}).")
{
    public decimal Value { get; } = value;
    public decimal Balance { get; } = balance;
}

internal class PaymentAlreadyVoidedException(Guid value)
    : DomainException($"Payment '{value}' is already voided.")
{
    public Guid Value { get; } = value;
}
