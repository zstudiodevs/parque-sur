using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class PlanFeeAmountNegativeException(decimal value)
    : DomainException($"The fee amount cannot be negative. Provided value: {value}")
{
    public decimal Value { get; } = value;
}
