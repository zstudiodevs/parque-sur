using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Persistence.Exceptions;

internal class PlanNameAlreadyExistsException(string value)
    : ConflictException($"A plan named '{value}' already exists.")
{
    public string Value { get; } = value;
}
