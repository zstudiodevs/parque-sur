using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Persistence.Exceptions;

internal class StaffRoleNotAssignedException(string value)
    : NotFoundException($"The user does not have the role '{value}'.")
{
    public string Value { get; } = value;
}
