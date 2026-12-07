using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Persistence.Exceptions;

internal class StaffRoleUnknownException(string value)
    : PersistenceException($"Role '{value}' does not exist.")
{
    public string Value { get; } = value;
}
