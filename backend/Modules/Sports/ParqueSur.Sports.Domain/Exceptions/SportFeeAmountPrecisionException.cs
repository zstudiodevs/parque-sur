using ParqueSur.Shared.Exceptions;
using ParqueSur.Sports.Domain.Constants;

namespace ParqueSur.Sports.Domain.Exceptions;

internal class SportFeeAmountPrecisionException(decimal value)
    : DomainException($"The fee amount can have at most {SportFeeConstants.AmountScale} decimal places. Provided value: {value}")
{
    public decimal Value { get; } = value;
}
