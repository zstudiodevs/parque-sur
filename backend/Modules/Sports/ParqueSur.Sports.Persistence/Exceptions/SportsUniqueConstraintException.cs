using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Sports.Persistence.Exceptions;

/// <summary>Un índice único rechazó la escritura (p. ej. dos altas simultáneas con el mismo nombre).</summary>
internal class SportsUniqueConstraintException(Exception innerException)
    : ConflictException($"The change conflicts with existing data: {innerException.Message}")
{
}
