using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Persistence.Exceptions;

/// <summary>El socio ya entrena (o va a entrenar) esa categoría.</summary>
internal class CoachAlreadyAssignedException(Guid value)
    : ConflictException($"The member is already assigned to category '{value}'.")
{
    public Guid Value { get; } = value;
}
