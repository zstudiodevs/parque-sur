using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Schedule.Application.Exceptions;

/// <summary>Solo los entrenadores vigentes de la categoría (y los Admin) gestionan sus partidos.</summary>
internal class NotMatchManagerException(Guid categoryId)
    : ForbiddenException($"The user cannot manage matches of category '{categoryId}'.")
{
    public Guid Value { get; } = categoryId;
}

/// <summary>El partido no es de una categoría que entrene ni tiene citado a nadie de su grupo.</summary>
internal class MatchAccessDeniedException(Guid matchId)
    : ForbiddenException($"The user cannot see match '{matchId}'.")
{
    public Guid Value { get; } = matchId;
}

/// <summary>Solo contesta el propio jugador o el titular de su grupo.</summary>
internal class CannotRespondCallupException(Guid memberId)
    : ForbiddenException($"The user cannot respond for member '{memberId}'.")
{
    public Guid Value { get; } = memberId;
}

/// <summary>La categoría no existe en Sports.</summary>
internal class MatchCategoryNotFoundException(Guid categoryId)
    : NotFoundException($"Category '{categoryId}' was not found.")
{
    public Guid Value { get; } = categoryId;
}

/// <summary>La categoría (o su deporte) está inactiva: no se le programan partidos.</summary>
internal class MatchCategoryNotAvailableException(Guid categoryId)
    : DomainException($"Category '{categoryId}' is not active.")
{
    public Guid Value { get; } = categoryId;
}

/// <summary>Solo se cita a miembros con inscripción activa en la categoría.</summary>
internal class CallupMemberNotPlayerException(Guid memberId)
    : DomainException($"Member '{memberId}' is not an active player of the category.")
{
    public Guid Value { get; } = memberId;
}

/// <summary>Los eventos de un deporte los gestionan los Admin y su subcomisión (no los entrenadores).</summary>
internal class NotEventManagerException(Guid sportId)
    : ForbiddenException($"The user cannot manage events of sport '{sportId}'.")
{
    public Guid Value { get; } = sportId;
}

/// <summary>El evento no es de un deporte que gestione ni va dirigido a nadie de su grupo.</summary>
internal class SportEventAccessDeniedException(Guid eventId)
    : ForbiddenException($"The user cannot see event '{eventId}'.")
{
    public Guid Value { get; } = eventId;
}

/// <summary>Solo contesta el propio socio o el titular de su grupo.</summary>
internal class CannotRespondSportEventException(Guid memberId)
    : ForbiddenException($"The user cannot respond for member '{memberId}'.")
{
    public Guid Value { get; } = memberId;
}

/// <summary>El deporte no existe en Sports.</summary>
internal class SportEventSportNotFoundException(Guid sportId)
    : NotFoundException($"Sport '{sportId}' was not found.")
{
    public Guid Value { get; } = sportId;
}

/// <summary>El deporte está inactivo: no se le programan eventos.</summary>
internal class SportEventSportNotAvailableException(Guid sportId)
    : DomainException($"Sport '{sportId}' is not active.")
{
    public Guid Value { get; } = sportId;
}

/// <summary>La categoría no es del deporte del evento o está inactiva.</summary>
internal class SportEventCategoryNotAvailableException(Guid categoryId)
    : DomainException($"Category '{categoryId}' is not an active category of the sport of the event.")
{
    public Guid Value { get; } = categoryId;
}

/// <summary>El evento no va dirigido a ese socio (no juega en el deporte ni en las categorías elegidas).</summary>
internal class SportEventMemberNotInvitedException(Guid memberId)
    : DomainException($"Member '{memberId}' is not invited to the event.")
{
    public Guid Value { get; } = memberId;
}
