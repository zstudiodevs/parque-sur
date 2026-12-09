using ParqueSur.Members.Domain.Exceptions;

namespace ParqueSur.Members.Domain.Entities;

/// <summary>
/// Un socio integra la subcomisión de un deporte (de Sports: aquí solo su Id) desde <see cref="From"/> hasta
/// <see cref="To"/> (inclusive; null mientras sigue). Gestiona los partidos y entrenamientos de todas las categorías
/// del deporte. Es el historial de quién integró cada subcomisión: no se borra una vez empezada.
/// </summary>
internal class SportCommitteeAssignment
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid MemberId { get; private set; }
    public Guid SportId { get; private set; }
    public DateOnly From { get; private set; }
    public DateOnly? To { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private SportCommitteeAssignment() { }

    internal static SportCommitteeAssignment Create(Guid memberId, Guid sportId, DateOnly from) =>
        new() { MemberId = memberId, SportId = sportId, From = from };

    public bool HasStartedOn(DateOnly date) => From <= date;

    public bool HasEndedBy(DateOnly date) => To < date;

    public bool IsCurrentOn(DateOnly date) => HasStartedOn(date) && !HasEndedBy(date);

    /// <summary>Deja la subcomisión desde hoy: ayer fue el último día.</summary>
    internal void End(DateOnly today)
    {
        if (!HasStartedOn(today.AddDays(-1)) || HasEndedBy(today))
            throw new CommitteeAssignmentNotEndableException(Id);

        To = today.AddDays(-1);
    }
}
