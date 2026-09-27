using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Exceptions;

namespace ParqueSur.Members.Domain.Entities;

/// <summary>
/// Un socio entrena una categoría (de Sports: aquí solo sus Ids) desde <see cref="From"/> hasta <see cref="To"/>
/// (inclusive; null mientras sigue). Es el historial de quién entrenó qué: no se borra una vez empezada.
/// </summary>
internal class CoachAssignment
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid MemberId { get; private set; }
    public Guid SportId { get; private set; }
    public Guid CategoryId { get; private set; }
    public CoachRole Role { get; private set; }
    public DateOnly From { get; private set; }
    public DateOnly? To { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    private CoachAssignment() { }

    internal static CoachAssignment Create(Guid memberId, Guid sportId, Guid categoryId, CoachRole role, DateOnly from)
    {
        if (!Enum.IsDefined(role))
            throw new CoachRoleInvalidException(role);

        return new CoachAssignment
        {
            MemberId = memberId,
            SportId = sportId,
            CategoryId = categoryId,
            Role = role,
            From = from,
        };
    }

    public bool HasStartedOn(DateOnly date) => From <= date;

    public bool HasEndedBy(DateOnly date) => To < date;

    public bool IsCurrentOn(DateOnly date) => HasStartedOn(date) && !HasEndedBy(date);

    /// <summary>Deja de entrenar la categoría desde hoy: ayer fue el último día.</summary>
    internal void End(DateOnly today)
    {
        if (!HasStartedOn(today.AddDays(-1)) || HasEndedBy(today))
            throw new CoachAssignmentNotEndableException(Id);

        To = today.AddDays(-1);
        UpdatedAt = DateTime.UtcNow;
    }
}
