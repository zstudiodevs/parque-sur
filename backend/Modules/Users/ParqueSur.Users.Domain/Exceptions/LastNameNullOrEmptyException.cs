using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Domain.Exceptions;

internal class LastNameNullOrEmptyException(string value)
    : DomainException($"The last name cannot be null or empty. Provided value: {value}")
{
    public string Value { get; } = value;
}
