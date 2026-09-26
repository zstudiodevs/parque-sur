using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Persistence.Exceptions;

internal class InvalidCredentialsException(string email)
    : PersistenceException("Invalid email or password.")
{
    public string Value { get; } = email;
}
