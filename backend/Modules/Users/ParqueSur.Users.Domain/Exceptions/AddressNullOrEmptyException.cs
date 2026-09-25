using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Domain.Exceptions;

internal class AddressNullOrEmptyException(string value)
    : DomainException($"The address cannot be null or empty. Provided value: {value}")
{
    public string Value { get; } = value;
}
