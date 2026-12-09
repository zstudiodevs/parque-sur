using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Domain.Exceptions;

internal class StreetNullOrEmptyException(string value)
    : DomainException($"The street cannot be null or empty. Provided value: {value}")
{
    public string Value { get; } = value;
}
