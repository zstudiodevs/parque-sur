using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Domain.Exceptions;

internal class FirstNameNullOrEmptyException(string value)
    : DomainException($"The first name cannot be null or empty. Provided value: {value}")
{
    public string Value { get; } = value;
}
