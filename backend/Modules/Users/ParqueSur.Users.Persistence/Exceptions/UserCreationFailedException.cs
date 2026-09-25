using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Persistence.Exceptions;

internal class UserCreationFailedException(IReadOnlyCollection<string> errors)
    : PersistenceException($"User creation failed: {string.Join(" ", errors)}")
{
    public IReadOnlyCollection<string> Errors { get; } = errors;
}
