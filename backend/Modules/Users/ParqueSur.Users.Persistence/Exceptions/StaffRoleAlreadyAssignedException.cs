using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Persistence.Exceptions;

internal class StaffRoleAlreadyAssignedException(string value)
    : ConflictException($"The user already has the role '{value}'.")
{
    public string Value { get; } = value;
}
