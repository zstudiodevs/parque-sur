using ParqueSur.Shared.Exceptions;
using ParqueSur.Sports.Domain.Constants;

namespace ParqueSur.Sports.Domain.Exceptions;

internal class CategoryAgeOutOfRangeException(int value)
    : DomainException($"Category ages must be between {CategoryConstants.AgeMin} and {CategoryConstants.AgeMax}. Provided value: {value}")
{
    public int Value { get; } = value;
}
