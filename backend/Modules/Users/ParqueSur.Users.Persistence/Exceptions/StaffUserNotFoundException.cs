using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Persistence.Exceptions;

/// <summary>No hay una cuenta (no borrada) con ese email o Id.</summary>
internal class StaffUserNotFoundException(string value)
    : NotFoundException($"User '{value}' was not found.")
{
    public string Value { get; } = value;
}
