using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Persistence.Exceptions;

/// <summary>La cuenta está bloqueada por contraseñas incorrectas hasta <see cref="LockoutEnd"/>.</summary>
internal class AccountLockedOutException(string email, DateTimeOffset? lockoutEnd)
    : PersistenceException("Too many failed login attempts. The account is temporarily locked.")
{
    public string Value { get; } = email;
    public DateTimeOffset? LockoutEnd { get; } = lockoutEnd;
}
