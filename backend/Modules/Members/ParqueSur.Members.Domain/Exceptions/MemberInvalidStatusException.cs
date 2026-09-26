using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class MemberInvalidStatusException(MemberStatus value)
    : DomainException($"The operation is not allowed in the current member status. Provided value: {value}")
{
    public MemberStatus Value { get; } = value;
}
