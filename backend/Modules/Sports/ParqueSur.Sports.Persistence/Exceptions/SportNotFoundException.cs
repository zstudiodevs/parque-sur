using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Sports.Persistence.Exceptions;

internal class SportNotFoundException(Guid sportId)
    : NotFoundException($"Sport '{sportId}' was not found.")
{
    public Guid Value { get; } = sportId;
}
