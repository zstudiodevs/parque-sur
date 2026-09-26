using ParqueSur.Members.Domain.Constants;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class FamilyHolderMinAgeException(DateOnly value)
    : DomainException($"The holder of a family plan must be at least {MembershipConstants.FamilyHolderMinAge} years old. Provided value: {value}")
{
    public DateOnly Value { get; } = value;
}
