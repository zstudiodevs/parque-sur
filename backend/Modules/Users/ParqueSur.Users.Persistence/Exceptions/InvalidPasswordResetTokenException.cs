using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Persistence.Exceptions;

internal class InvalidPasswordResetTokenException()
    : PersistenceException("Invalid or expired password reset token.")
{
}
