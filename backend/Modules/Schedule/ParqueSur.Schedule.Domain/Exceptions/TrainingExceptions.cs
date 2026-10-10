using ParqueSur.Schedule.Domain.Constants;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Schedule.Domain.Exceptions;

internal class TrainingDayInvalidException(DayOfWeek value)
    : DomainException($"The training day is not valid. Provided value: {value}")
{
    public DayOfWeek Value { get; } = value;
}

/// <summary>El entrenamiento tiene que terminar después de empezar (no cruza la medianoche).</summary>
internal class TrainingEndBeforeStartException(TimeOnly value)
    : DomainException($"The training must end after it starts. Provided end: {value:HH\\:mm}")
{
    public TimeOnly Value { get; } = value;
}

internal class TrainingLocationMaxLengthException(string value)
    : DomainException($"The location must have at most {TrainingConstants.LocationMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}

internal class TrainingCancelReasonMaxLengthException(string value)
    : DomainException($"The reason must have at most {TrainingConstants.CancelReasonMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}

/// <summary>Solo se suspende un día en que se entrena (el día de la semana del horario).</summary>
internal class TrainingDateNotOnSlotDayException(DateOnly value)
    : DomainException($"There is no training on {value:yyyy-MM-dd} for this schedule.")
{
    public DateOnly Value { get; } = value;
}

/// <summary>Los días que ya pasaron no se suspenden ni se restablecen.</summary>
internal class TrainingDateInPastException(DateOnly value)
    : DomainException($"The date {value:yyyy-MM-dd} has already passed.")
{
    public DateOnly Value { get; } = value;
}

internal class TrainingAlreadyCancelledException(DateOnly value)
    : DomainException($"The training of {value:yyyy-MM-dd} is already cancelled.")
{
    public DateOnly Value { get; } = value;
}

internal class TrainingNotCancelledException(DateOnly value)
    : DomainException($"The training of {value:yyyy-MM-dd} is not cancelled.")
{
    public DateOnly Value { get; } = value;
}
