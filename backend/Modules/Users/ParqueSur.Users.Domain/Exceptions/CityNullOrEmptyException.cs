using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Domain.Exceptions;

internal class CityNullOrEmptyException(string value)
    : DomainException($"The city cannot be null or empty. Provided value: {value}")
{
    public string Value { get; } = value;
}
