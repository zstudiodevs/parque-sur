using ParqueSur.Members.Domain.Constants;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class PlanFeeAmountPrecisionException(decimal value)
    : DomainException($"The fee amount can have at most {PlanConstants.FeeAmountScale} decimal places. Provided value: {value}")
{
    public decimal Value { get; } = value;
}
