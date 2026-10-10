using ParqueSur.Schedule.Domain.Constants;
using ParqueSur.Schedule.Domain.Exceptions;

namespace ParqueSur.Schedule.Domain.Entities;

/// <summary>
/// Horario fijo de entrenamiento de una categoría (de Sports: aquí solo sus Ids): todas las semanas un día, de
/// <see cref="StartTime"/> a <see cref="EndTime"/> en la hora del club. Es el agregado raíz de sus días suspendidos
/// (<see cref="TrainingCancellation"/>).
/// </summary>
internal class TrainingSlot
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid SportId { get; private set; }
    public Guid CategoryId { get; private set; }
    public DayOfWeek DayOfWeek { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public string? Location { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private readonly List<TrainingCancellation> cancellations = [];
    public IReadOnlyCollection<TrainingCancellation> Cancellations => cancellations;

    private TrainingSlot() { }

    internal static TrainingSlot Create(
        Guid sportId, Guid categoryId, DayOfWeek dayOfWeek, TimeOnly startTime, TimeOnly endTime, string? location, Guid createdByUserId)
    {
        var slot = new TrainingSlot { SportId = sportId, CategoryId = categoryId, CreatedByUserId = createdByUserId };
        slot.Update(dayOfWeek, startTime, endTime, location);
        return slot;
    }

    /// <summary>Cambia el horario. Los días suspendidos que ya no caen en el nuevo día de la semana dejan de tener sentido y se quitan.</summary>
    internal void Update(DayOfWeek dayOfWeek, TimeOnly startTime, TimeOnly endTime, string? location)
    {
        if (!Enum.IsDefined(dayOfWeek))
            throw new TrainingDayInvalidException(dayOfWeek);
        if (endTime <= startTime)
            throw new TrainingEndBeforeStartException(endTime);

        DayOfWeek = dayOfWeek;
        StartTime = startTime;
        EndTime = endTime;
        Location = Match.Optional(location, TrainingConstants.LocationMaxLength, v => new TrainingLocationMaxLengthException(v));
        cancellations.RemoveAll(c => c.Date.DayOfWeek != dayOfWeek);
    }

    public bool IsCancelledOn(DateOnly date) => cancellations.Any(c => c.Date == date);

    internal void Cancel(DateOnly date, string? reason, Guid cancelledByUserId, DateOnly today, DateTime now)
    {
        EnsureUpcomingTrainingDay(date, today);
        if (IsCancelledOn(date))
            throw new TrainingAlreadyCancelledException(date);

        cancellations.Add(TrainingCancellation.Create(Id, date, reason, cancelledByUserId, now));
    }

    /// <summary>Vuelve a entrenarse un día que se había suspendido.</summary>
    internal void Restore(DateOnly date, DateOnly today)
    {
        if (date < today)
            throw new TrainingDateInPastException(date);
        if (cancellations.RemoveAll(c => c.Date == date) == 0)
            throw new TrainingNotCancelledException(date);
    }

    private void EnsureUpcomingTrainingDay(DateOnly date, DateOnly today)
    {
        if (date < today)
            throw new TrainingDateInPastException(date);
        if (date.DayOfWeek != DayOfWeek)
            throw new TrainingDateNotOnSlotDayException(date);
    }
}
