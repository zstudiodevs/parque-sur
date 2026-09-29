using ParqueSur.Schedule.Contracts.Enums;
using ParqueSur.Schedule.Domain.Constants;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Schedule.Domain.Exceptions;

internal class MatchOpponentNullOrEmptyException(string value)
    : DomainException($"The opponent is required. Provided value: {value}")
{
    public string Value { get; } = value;
}

internal class MatchOpponentMinLengthException(string value)
    : DomainException($"The opponent must have at least {MatchConstants.OpponentMinLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}

internal class MatchOpponentMaxLengthException(string value)
    : DomainException($"The opponent must have at most {MatchConstants.OpponentMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}

internal class MatchLocationMaxLengthException(string value)
    : DomainException($"The location must have at most {MatchConstants.LocationMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}

internal class MatchNotesMaxLengthException(string value)
    : DomainException($"The notes must have at most {MatchConstants.NotesMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}

/// <summary>No se programa (ni se reprograma) un partido para un momento que ya pasó.</summary>
internal class MatchStartsInPastException(DateTime value)
    : DomainException($"The match must start in the future. Provided value: {value:O}")
{
    public DateTime Value { get; } = value;
}

/// <summary>El horario de presentación es antes del inicio (o igual).</summary>
internal class MatchMeetAfterStartException(DateTime value)
    : DomainException($"The meeting time must not be after the start of the match. Provided value: {value:O}")
{
    public DateTime Value { get; } = value;
}

/// <summary>El partido está suspendido: no se modifica ni se contesta la citación.</summary>
internal class MatchCancelledException(Guid value)
    : DomainException($"Match '{value}' is cancelled.")
{
    public Guid Value { get; } = value;
}

/// <summary>El partido ya empezó: la citación y las respuestas quedan como estaban.</summary>
internal class MatchAlreadyStartedException(Guid value)
    : DomainException($"Match '{value}' has already started.")
{
    public Guid Value { get; } = value;
}

internal class MemberNotCalledException(Guid value)
    : DomainException($"Member '{value}' is not called up for this match.")
{
    public Guid Value { get; } = value;
}

/// <summary>Solo se contesta que va o que no va.</summary>
internal class CallupResponseInvalidException(CallupResponse value)
    : DomainException($"The response must be Confirmed or Declined. Provided value: {value}")
{
    public CallupResponse Value { get; } = value;
}

internal class CallupNoteMaxLengthException(string value)
    : DomainException($"The note must have at most {MatchConstants.CallupNoteMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
