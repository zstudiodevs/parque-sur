using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Persistence.Exceptions;

internal class MembershipNotFoundException(Guid value)
    : NotFoundException($"Membership '{value}' was not found.")
{
    public Guid Value { get; } = value;
}
