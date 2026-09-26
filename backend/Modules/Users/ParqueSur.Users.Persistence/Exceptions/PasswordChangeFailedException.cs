using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Persistence.Exceptions;

internal class PasswordChangeFailedException(IReadOnlyCollection<string> errors)
    : PersistenceException($"Password change failed: {string.Join(" ", errors)}")
{
    public IReadOnlyCollection<string> Errors { get; } = errors;
}
