namespace ParqueSur.Shared.Exceptions;

/// <summary>La operación choca con datos existentes (p. ej. un nombre único repetido). La API responde 409.</summary>
public abstract class ConflictException(string message) : PersistenceException(message)
{
}
