namespace ParqueSur.Shared.Exceptions;

/// <summary>El usuario no puede hacer esta operación sobre este recurso (p. ej. no es su titular). La API responde 403.</summary>
public abstract class ForbiddenException(string message) : PersistenceException(message)
{
}
