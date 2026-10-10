using ParqueSur.Schedule.Domain.Constants;
using ParqueSur.Schedule.Domain.Exceptions;

namespace ParqueSur.Schedule.Domain.Entities;

/// <summary>Un día en que no se entrena (lluvia, cancha ocupada…). Se crea y se quita solo a través de <see cref="TrainingSlot"/>.</summary>
internal class TrainingCancellation
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid SlotId { get; private set; }
    public DateOnly Date { get; private set; }
    public string? Reason { get; private set; }
    public Guid CancelledByUserId { get; private set; }
    public DateTime CancelledAt { get; private set; }

    private TrainingCancellation() { }

    internal static TrainingCancellation Create(Guid slotId, DateOnly date, string? reason, Guid cancelledByUserId, DateTime now) => new()
    {
        SlotId = slotId,
        Date = date,
        Reason = Match.Optional(reason, TrainingConstants.CancelReasonMaxLength, v => new TrainingCancelReasonMaxLengthException(v)),
        CancelledByUserId = cancelledByUserId,
        CancelledAt = now,
    };
}
