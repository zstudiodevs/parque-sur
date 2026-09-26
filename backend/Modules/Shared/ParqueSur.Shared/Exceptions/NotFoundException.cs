namespace ParqueSur.Shared.Exceptions;

/// <summary>El recurso pedido no existe. La API responde 404.</summary>
public abstract class NotFoundException(string message) : PersistenceException(message)
{
}
