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
