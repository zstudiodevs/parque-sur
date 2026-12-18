using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

/// <summary>Trae caracteres que no se aceptan (ver <c>TextRules</c> de Shared).</summary>
internal class MinorFirstNameInvalidCharactersException(string value)
    : DomainException($"The minor's first name contains characters that are not allowed. Provided value: {value}")
{
    public string Value { get; } = value;
}
