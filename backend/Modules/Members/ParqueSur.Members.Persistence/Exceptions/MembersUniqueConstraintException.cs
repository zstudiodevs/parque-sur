using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Persistence.Exceptions;

/// <summary>Un índice único rechazó la escritura (p. ej. el mismo usuario en dos afiliaciones a la vez).</summary>
internal class MembersUniqueConstraintException(Exception innerException)
    : ConflictException($"The change conflicts with existing data: {innerException.Message}")
{
}
