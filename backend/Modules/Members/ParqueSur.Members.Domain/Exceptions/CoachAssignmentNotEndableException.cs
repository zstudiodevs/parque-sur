using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

/// <summary>La asignación ya terminó, o empezó hoy o después (esas se borran en lugar de terminarse).</summary>
internal class CoachAssignmentNotEndableException(Guid value)
    : DomainException($"The coach assignment has already ended or has not started yet. Provided value: {value}")
{
    public Guid Value { get; } = value;
}
