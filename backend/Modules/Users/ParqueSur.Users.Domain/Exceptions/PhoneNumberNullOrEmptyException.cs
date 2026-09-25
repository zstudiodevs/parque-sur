using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Domain.Exceptions;

internal class PhoneNumberNullOrEmptyException(string value)
    : DomainException($"The phone number cannot be null or empty. Provided value: {value}")
{
    public string Value { get; } = value;
}
