using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Persistence.Exceptions;

internal class StaffRoleChangeFailedException(IReadOnlyCollection<string> errors)
    : PersistenceException($"Role change failed: {string.Join(" ", errors)}")
{
    public IReadOnlyCollection<string> Errors { get; } = errors;
}
