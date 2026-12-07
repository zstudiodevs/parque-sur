using ParqueSur.Schedule.Contracts.Enums;
using ParqueSur.Schedule.Domain.Constants;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Schedule.Domain.Exceptions;

internal class SportEventTitleNullOrEmptyException(string value)
    : DomainException($"The title is required. Provided value: {value}")
{
    public string Value { get; } = value;
}

internal class SportEventTitleMinLengthException(string value)
    : DomainException($"The title must have at least {SportEventConstants.TitleMinLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}

internal class SportEventTitleMaxLengthException(string value)
    : DomainException($"The title must have at most {SportEventConstants.TitleMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}

internal class SportEventDescriptionMaxLengthException(string value)
    : DomainException($"The description must have at most {SportEventConstants.DescriptionMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}

internal class SportEventLocationMaxLengthException(string value)
    : DomainException($"The location must have at most {SportEventConstants.LocationMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}

/// <summary>No se programa (ni se reprograma) un evento para un momento que ya pasó.</summary>
internal class SportEventStartsInPastException(DateTime value)
    : DomainException($"The event must start in the future. Provided value: {value:O}")
{
    public DateTime Value { get; } = value;
}

/// <summary>El fin, si se indica, es después del inicio.</summary>
internal class SportEventEndsBeforeStartException(DateTime value)
    : DomainException($"The end of the event must be after its start. Provided value: {value:O}")
{
    public DateTime Value { get; } = value;
}

/// <summary>El evento está suspendido: no se modifica ni se contesta.</summary>
internal class SportEventCancelledException(Guid value)
    : DomainException($"Event '{value}' is cancelled.")
{
    public Guid Value { get; } = value;
}

/// <summary>El evento ya empezó: las respuestas quedan como estaban.</summary>
internal class SportEventAlreadyStartedException(Guid value)
    : DomainException($"Event '{value}' has already started.")
{
    public Guid Value { get; } = value;
}

/// <summary>Solo se contesta que va o que no va.</summary>
internal class SportEventResponseInvalidException(CallupResponse value)
    : DomainException($"The response must be Confirmed or Declined. Provided value: {value}")
{
    public CallupResponse Value { get; } = value;
}
