using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Domain.Exceptions;

internal class UserDeletedException(Guid value)
    : DomainException($"The user has been deleted and cannot be modified. User id: {value}")
{
    public Guid Value { get; } = value;
}
