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

/// <summary>Solo el titular gestiona la afiliación (agregar/quitar miembros, retirar la solicitud).</summary>
internal class NotMembershipHolderException(Guid userId)
    : ForbiddenException($"User '{userId}' is not the holder of the membership.")
{
    public Guid Value { get; } = userId;
}
