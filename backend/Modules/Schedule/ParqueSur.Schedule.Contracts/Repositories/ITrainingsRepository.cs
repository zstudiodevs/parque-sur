using ParqueSur.Schedule.Contracts.Dtos;

namespace ParqueSur.Schedule.Contracts.Repositories;

/// <summary>Horarios fijos de entrenamiento y sus días suspendidos. Las categorías viven en Sports: aquí solo sus Ids.</summary>
public interface ITrainingsRepository
{
    Task<TrainingSlotDataDto> Get(Guid slotId, CancellationToken cancellationToken);

    /// <summary>Horarios de esas categorías (por día y hora), con los días suspendidos de hoy en adelante.</summary>
    Task<IReadOnlyList<TrainingSlotDataDto>> GetByCategories(IReadOnlyCollection<Guid> categoryIds, CancellationToken cancellationToken);

    Task<TrainingSlotDataDto> Create(
        Guid sportId, Guid categoryId, DayOfWeek dayOfWeek, TimeOnly startTime, TimeOnly endTime, string? location, Guid createdByUserId,
        CancellationToken cancellationToken);

    Task<TrainingSlotDataDto> Update(
        Guid slotId, DayOfWeek dayOfWeek, TimeOnly startTime, TimeOnly endTime, string? location, CancellationToken cancellationToken);

    /// <summary>Quita el horario (con sus suspensiones) y devuelve cómo era.</summary>
    Task<TrainingSlotDataDto> Delete(Guid slotId, CancellationToken cancellationToken);

    Task<TrainingSlotDataDto> Cancel(Guid slotId, DateOnly date, string? reason, Guid cancelledByUserId, CancellationToken cancellationToken);

    Task<TrainingSlotDataDto> Restore(Guid slotId, DateOnly date, CancellationToken cancellationToken);
}
