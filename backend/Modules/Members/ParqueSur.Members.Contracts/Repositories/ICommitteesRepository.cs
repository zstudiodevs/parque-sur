using ParqueSur.Members.Contracts.Dtos;

namespace ParqueSur.Members.Contracts.Repositories;

/// <summary>Integrantes de las subcomisiones de cada deporte. Los deportes viven en Sports: aquí solo sus Ids.</summary>
public interface ICommitteesRepository
{
    /// <param name="includeEnded">Incluir las que ya terminaron (si no: vigentes y programadas).</param>
    Task<IReadOnlyList<CommitteeAssignmentDataDto>> GetAssignments(Guid? sportId, bool includeEnded, CancellationToken cancellationToken);

    /// <summary>Asignaciones vigentes hoy del usuario, si sigue siendo socio activo (vacío si no integra ninguna).</summary>
    Task<IReadOnlyList<CommitteeAssignmentDataDto>> GetCurrentAssignmentsOfUser(Guid userId, CancellationToken cancellationToken);

    /// <summary>El usuario debe ser socio activo de una afiliación activa y no integrar ya esa subcomisión.</summary>
    Task<CommitteeAssignmentDataDto> Assign(Guid userId, Guid sportId, DateOnly from, CancellationToken cancellationToken);

    /// <summary>
    /// Termina la asignación (ayer fue su último día); si todavía no había empezado, la borra. Devuelve cómo quedó
    /// (o cómo era, si se borró).
    /// </summary>
    Task<CommitteeAssignmentDataDto> End(Guid assignmentId, CancellationToken cancellationToken);
}
