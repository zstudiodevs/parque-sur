using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

/// <summary>Todo el personal debe ser socio: el usuario no es miembro activo de una afiliación activa.</summary>
internal class CommitteeNotActiveMemberException(Guid value)
    : DomainException($"User '{value}' is not an active member of an active membership.")
{
    public Guid Value { get; } = value;
}
