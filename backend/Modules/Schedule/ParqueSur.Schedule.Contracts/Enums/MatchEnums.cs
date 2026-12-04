namespace ParqueSur.Schedule.Contracts.Enums;

/// <summary>Un partido programado o suspendido (no se borra: queda el historial de la citación).</summary>
public enum MatchStatus
{
    Scheduled = 1,
    Cancelled = 2,
}

/// <summary>Respuesta de un citado: todavía no contestó, va o no va.</summary>
public enum CallupResponse
{
    Pending = 1,
    Confirmed = 2,
    Declined = 3,
}

/// <summary>Un evento del deporte programado o suspendido (no se borra).</summary>
public enum SportEventStatus
{
    Scheduled = 1,
    Cancelled = 2,
}
