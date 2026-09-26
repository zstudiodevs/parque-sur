using ParqueSur.Members.Domain.Constants;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class PlanNameMinLengthException(string value)
    : DomainException($"The plan name must have at least {PlanConstants.NameMinLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
