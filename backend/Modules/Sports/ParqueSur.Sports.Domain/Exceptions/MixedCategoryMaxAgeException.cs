using ParqueSur.Shared.Exceptions;
using ParqueSur.Sports.Domain.Constants;

namespace ParqueSur.Sports.Domain.Exceptions;

internal class MixedCategoryMaxAgeException(int? value)
    : DomainException($"Mixed categories must have a maximum age of {CategoryConstants.MixedMaxAge} or less. Provided value: {value}")
{
    public int? Value { get; } = value;
}
