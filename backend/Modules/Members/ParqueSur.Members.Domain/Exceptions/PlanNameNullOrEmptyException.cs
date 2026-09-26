using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class PlanNameNullOrEmptyException(string value)
    : DomainException($"The plan name cannot be null or empty. Provided value: {value}")
{
    public string Value { get; } = value;
}
