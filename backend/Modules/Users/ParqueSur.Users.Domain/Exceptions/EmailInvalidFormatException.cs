using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Domain.Exceptions;

internal class EmailInvalidFormatException(string value)
    : DomainException($"The email has an invalid format. Provided value: {value}")
{
    public string Value { get; } = value;
}
