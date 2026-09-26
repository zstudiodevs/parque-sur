using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Persistence.Exceptions;

internal class UserUpdateFailedException(IReadOnlyCollection<string> errors)
    : PersistenceException($"User update failed: {string.Join(" ", errors)}")
{
    public IReadOnlyCollection<string> Errors { get; } = errors;
}
