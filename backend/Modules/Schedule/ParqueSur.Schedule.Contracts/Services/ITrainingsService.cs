using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Schedule.Contracts.Services;

/// <summary>
/// Entrenamientos: horarios fijos por categoría que gestionan sus entrenadores y los Admin (<c>isAdmin</c> lo informa la
/// API), y los días suspendidos. Los ven los jugadores de la categoría (y los titulares de sus grupos).
/// </summary>
public interface ITrainingsService
{
    /// <summary>Entrenamientos de los próximos <paramref name="days"/> días (desde hoy) que entrena el usuario o en los que juega alguien de su grupo.</summary>
    Task<OperationResult<IReadOnlyList<TrainingOccurrenceDto>>> GetMyUpcomingAsync(
        Guid userId, bool isAdmin, int days, CancellationToken cancellationToken);

    /// <summary>Horarios de una categoría. Entrenador o Admin.</summary>
    Task<OperationResult<IReadOnlyList<TrainingSlotDto>>> GetByCategoryAsync(
        Guid userId, bool isAdmin, Guid categoryId, CancellationToken cancellationToken);

    Task<OperationResult<TrainingSlotDto>> CreateAsync(Guid userId, bool isAdmin, CreateTrainingSlotRequest request, CancellationToken cancellationToken);
    Task<OperationResult<TrainingSlotDto>> UpdateAsync(
        Guid userId, bool isAdmin, Guid slotId, UpdateTrainingSlotRequest request, CancellationToken cancellationToken);
    Task<OperationResult<bool>> DeleteAsync(Guid userId, bool isAdmin, Guid slotId, CancellationToken cancellationToken);
    Task<OperationResult<TrainingSlotDto>> CancelAsync(
        Guid userId, bool isAdmin, Guid slotId, CancelTrainingRequest request, CancellationToken cancellationToken);
    Task<OperationResult<TrainingSlotDto>> RestoreAsync(Guid userId, bool isAdmin, Guid slotId, DateOnly date, CancellationToken cancellationToken);
}
