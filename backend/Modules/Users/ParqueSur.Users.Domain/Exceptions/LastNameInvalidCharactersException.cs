using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Domain.Exceptions;

/// <summary>Trae caracteres que no se aceptan (ver <c>TextRules</c> de Shared).</summary>
internal class LastNameInvalidCharactersException(string value)
    : DomainException($"The last name contains characters that are not allowed. Provided value: {value}")
{
    public string Value { get; } = value;
}
