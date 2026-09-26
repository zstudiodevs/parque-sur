using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Sports.Domain.Exceptions;

internal class CategoryAgeRangeException(int minAge, int maxAge)
    : DomainException($"The category minimum age cannot be greater than the maximum age. Provided values: {minAge}-{maxAge}")
{
    public int MinAge { get; } = minAge;
    public int MaxAge { get; } = maxAge;
}
