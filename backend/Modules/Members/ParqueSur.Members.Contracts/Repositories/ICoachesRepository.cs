using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;

namespace ParqueSur.Members.Contracts.Repositories;

/// <summary>Asignaciones de entrenadores a categorías. Categorías y deportes viven en Sports: aquí solo sus Ids.</summary>
public interface ICoachesRepository
{
    /// <param name="includeEnded">Incluir las que ya terminaron (si no: vigentes y programadas).</param>
    Task<IReadOnlyList<CoachAssignmentDataDto>> GetAssignments(Guid? sportId, bool includeEnded, CancellationToken cancellationToken);

    /// <summary>Asignaciones vigentes hoy del usuario (vacío si no es entrenador).</summary>
    Task<IReadOnlyList<CoachAssignmentDataDto>> GetCurrentAssignmentsOfUser(Guid userId, CancellationToken cancellationToken);

    /// <summary>El usuario debe ser socio activo de una afiliación activa y no estar ya asignado a la categoría.</summary>
    Task<CoachAssignmentDataDto> Assign(
        Guid userId, Guid sportId, Guid categoryId, CoachRole role, DateOnly from, CancellationToken cancellationToken);

    /// <summary>
    /// Termina la asignación (ayer fue su último día); si todavía no había empezado, la borra. Devuelve cómo quedó
    /// (o cómo era, si se borró).
    /// </summary>
    Task<CoachAssignmentDataDto> End(Guid assignmentId, CancellationToken cancellationToken);
}
