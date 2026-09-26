using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Persistence.Exceptions;

internal class InvalidRefreshTokenException()
    : PersistenceException("Invalid or expired refresh token.")
{
}
