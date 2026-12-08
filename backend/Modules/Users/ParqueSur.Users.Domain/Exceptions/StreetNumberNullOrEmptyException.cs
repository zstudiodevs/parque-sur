using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Domain.Exceptions;

internal class StreetNumberNullOrEmptyException(string value)
    : DomainException($"The street number cannot be null or empty. Provided value: {value}")
{
    public string Value { get; } = value;
}
