using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Sports.Persistence.Exceptions;

internal class SportNameAlreadyExistsException(string name)
    : ConflictException($"A sport named '{name}' already exists.")
{
    public string Value { get; } = name;
}
