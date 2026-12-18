namespace ParqueSur.Shared.Exceptions;

/// <summary>Un texto trae etiquetas HTML (ver <c>TextRules</c>).</summary>
public class MarkupNotAllowedException(string value)
    : DomainException($"The text must not contain HTML tags. Provided value: {value}")
{
    public string Value { get; } = value;
}

/// <summary>Un título corto trae una dirección web o un email (ver <c>TextRules</c>).</summary>
public class LinkNotAllowedException(string value)
    : DomainException($"The text must not contain links or web addresses. Provided value: {value}")
{
    public string Value { get; } = value;
}

/// <summary>Un texto supera lo que se procesa en cualquier campo (no se incluye el valor, que puede ser enorme).</summary>
public class TextTooLongException(int length)
    : DomainException($"The text is too long to be processed. Provided length: {length}")
{
    public int Length { get; } = length;
}
