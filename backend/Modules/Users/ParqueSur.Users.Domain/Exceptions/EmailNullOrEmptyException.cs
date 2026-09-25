using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Domain.Exceptions;

internal class EmailNullOrEmptyException(string value)
    : DomainException($"The email cannot be null or empty. Provided value: {value}")
{
    public string Value { get; } = value;
}
