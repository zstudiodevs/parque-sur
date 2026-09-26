using ParqueSur.Members.Domain.Constants;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class PlanNameMaxLengthException(string value)
    : DomainException($"The plan name must have at most {PlanConstants.NameMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
