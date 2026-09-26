using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class MemberAlreadyInMembershipException(Guid value)
    : DomainException($"The user is already a member of this membership. Provided value: {value}")
{
    public Guid Value { get; } = value;
}
