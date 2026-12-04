using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Persistence.Exceptions;

/// <summary>El socio ya integra (o va a integrar) la subcomisión de ese deporte.</summary>
internal class CommitteeAlreadyAssignedException(Guid value)
    : ConflictException($"The member is already in the committee of sport '{value}'.")
{
    public Guid Value { get; } = value;
}
