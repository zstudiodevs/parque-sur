using ParqueSur.Members.Domain.Constants;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class PlanDescriptionMaxLengthException(string value)
    : DomainException($"The plan description must have at most {PlanConstants.DescriptionMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
