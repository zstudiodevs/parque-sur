using ParqueSur.Members.Domain.Constants;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class DependentMaxAgeException(DateOnly value)
    : DomainException($"Members without an account must be younger than {MembershipConstants.DependentMaxAge}. Provided value: {value}")
{
    public DateOnly Value { get; } = value;
}
