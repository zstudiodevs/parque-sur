using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Members.Contracts.Services;

/// <summary>
/// Entrenadores: es entrenador quien tiene alguna asignación vigente a una categoría (no es un rol de Identity).
/// Todo el personal debe ser socio activo.
/// </summary>
public interface ICoachesService
{
    /// <summary>Panel del entrenador de la sesión; sin asignaciones vigentes, la lista de deportes viene vacía.</summary>
    Task<OperationResult<CoachDashboardDto>> GetMyDashboardAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Plantel de una categoría que el usuario entrena hoy o de un deporte cuya subcomisión integra (403
    /// <c>NotCoachOfCategory</c> si no).
    /// </summary>
    Task<OperationResult<CoachRosterDto>> GetMyRosterAsync(Guid userId, Guid categoryId, CancellationToken cancellationToken);

    // Administración
    Task<OperationResult<IReadOnlyList<CoachAssignmentDto>>> SearchAsync(Guid? sportId, bool includeEnded, CancellationToken cancellationToken);
    Task<OperationResult<CoachAssignmentDto>> AssignAsync(AssignCoachRequest request, CancellationToken cancellationToken);
    Task<OperationResult<bool>> EndAsync(Guid assignmentId, CancellationToken cancellationToken);
}
