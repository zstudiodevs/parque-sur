using ParqueSur.Shared.Enums;

namespace ParqueSur.Schedule.Contracts.Dtos;

/// <summary>
/// Horario fijo de entrenamiento de una categoría: un día de la semana, de <paramref name="StartTime"/> a
/// <paramref name="EndTime"/> (hora del club). <paramref name="Cancellations"/>: los días suspendidos de hoy en adelante.
/// </summary>
public record TrainingSlotDto(
    Guid Id,
    Guid SportId,
    string SportName,
    Guid CategoryId,
    string CategoryName,
    CategoryGender CategoryGender,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? Location,
    IReadOnlyList<TrainingCancellationDto> Cancellations);

public record TrainingCancellationDto(DateOnly Date, string? Reason);

/// <summary>
/// Un entrenamiento concreto (el horario fijo en una fecha). <paramref name="CanManage"/>: el usuario lo puede suspender
/// (entrena la categoría o es Admin). <paramref name="Players"/>: quiénes de su grupo entrenan ahí (vacío para el entrenador).
/// </summary>
public record TrainingOccurrenceDto(
    Guid SlotId,
    Guid SportId,
    string SportName,
    Guid CategoryId,
    string CategoryName,
    CategoryGender CategoryGender,
    DateOnly Date,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? Location,
    bool IsCancelled,
    string? CancelReason,
    bool CanManage,
    IReadOnlyList<string> Players);

/// <summary>Alta de un horario (entrenador de la categoría o Admin).</summary>
public record CreateTrainingSlotRequest(Guid CategoryId, DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime, string? Location);

public record UpdateTrainingSlotRequest(DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime, string? Location);

/// <summary>Suspender un día (tiene que ser del día de la semana del horario, de hoy en adelante).</summary>
public record CancelTrainingRequest(DateOnly Date, string? Reason);

/// <summary>Lo que el repositorio sabe de un horario (los nombres los completa el servicio).</summary>
public record TrainingSlotDataDto(
    Guid Id,
    Guid SportId,
    Guid CategoryId,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? Location,
    IReadOnlyList<TrainingCancellationDto> Cancellations);
