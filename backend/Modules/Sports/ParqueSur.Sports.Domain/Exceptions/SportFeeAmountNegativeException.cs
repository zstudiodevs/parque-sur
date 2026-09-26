using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Sports.Domain.Exceptions;

internal class SportFeeAmountNegativeException(decimal value)
    : DomainException($"The fee amount cannot be negative. Provided value: {value}")
{
    public decimal Value { get; } = value;
}
