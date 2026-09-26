using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class MembershipInvalidStatusException(MembershipStatus value)
    : DomainException($"The operation is not allowed in the current membership status. Provided value: {value}")
{
    public MembershipStatus Value { get; } = value;
}
