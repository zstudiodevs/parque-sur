using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Application.Exceptions;

/// <summary>No hay un usuario (no borrado) con ese email: para sumarlo al grupo tiene que registrarse antes.</summary>
internal class MemberUserNotFoundException(string email)
    : NotFoundException($"There is no registered user with email '{email}'.")
{
    public string Value { get; } = email;
}

/// <summary>El usuario (de la sesión o titular de una afiliación) no existe o fue borrado.</summary>
internal class UserAccountNotFoundException(Guid userId)
    : NotFoundException($"User '{userId}' was not found.")
{
    public Guid Value { get; } = userId;
}

/// <summary>El usuario no tiene ninguna afiliación (ni viva ni anterior como titular).</summary>
internal class NoMembershipException(Guid userId)
    : NotFoundException($"User '{userId}' has no membership.")
{
    public Guid Value { get; } = userId;
}

/// <summary>El usuario no entrena hoy esa categoría ni integra la subcomisión del deporte: no puede ver su plantel.</summary>
internal class NotCoachOfCategoryException(Guid categoryId)
    : ForbiddenException($"The user is not a current coach of category '{categoryId}'.")
{
    public Guid Value { get; } = categoryId;
}

/// <summary>La categoría no existe en Sports.</summary>
internal class EnrollmentCategoryNotFoundException(Guid categoryId)
    : NotFoundException($"Category '{categoryId}' was not found.")
{
    public Guid Value { get; } = categoryId;
}

/// <summary>El miembro o la inscripción no pertenecen a la afiliación del usuario.</summary>
internal class MemberNotInMembershipException(Guid id)
    : NotFoundException($"'{id}' does not belong to the user's membership.")
{
    public Guid Value { get; } = id;
}

/// <summary>Solo el titular gestiona las inscripciones de los demás; cada socio con cuenta, las suyas.</summary>
internal class CannotManageMemberException(Guid memberId)
    : ForbiddenException($"The user cannot manage member '{memberId}'.")
{
    public Guid Value { get; } = memberId;
}

/// <summary>Solo el titular gestiona la afiliación (agregar/quitar miembros, retirar la solicitud).</summary>
internal class NotMembershipHolderException(Guid userId)
    : ForbiddenException($"User '{userId}' is not the holder of the membership.")
{
    public Guid Value { get; } = userId;
}

/// <summary>Solo se asignan entrenadores a categorías activas de deportes activos.</summary>
internal class CoachCategoryNotAvailableException(Guid categoryId)
    : DomainException($"The category or its sport is not active. Provided value: {categoryId}")
{
    public Guid Value { get; } = categoryId;
}

/// <summary>El deporte no existe en Sports.</summary>
internal class CommitteeSportNotFoundException(Guid sportId)
    : NotFoundException($"Sport '{sportId}' was not found.")
{
    public Guid Value { get; } = sportId;
}

/// <summary>Solo se arman subcomisiones de deportes activos.</summary>
internal class CommitteeSportNotAvailableException(Guid sportId)
    : DomainException($"The sport is not active. Provided value: {sportId}")
{
    public Guid Value { get; } = sportId;
}
