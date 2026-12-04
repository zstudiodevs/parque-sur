using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

/// <summary>La asignación a la subcomisión ya terminó, o empezó hoy o después (esas se borran en lugar de terminarse).</summary>
internal class CommitteeAssignmentNotEndableException(Guid value)
    : DomainException($"The committee assignment has already ended or has not started yet. Provided value: {value}")
{
    public Guid Value { get; } = value;
}
