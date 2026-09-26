using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Persistence.Exceptions;

internal class UserNotFoundException(Guid userId)
    : PersistenceException($"User '{userId}' was not found.")
{
    public Guid Value { get; } = userId;
}
