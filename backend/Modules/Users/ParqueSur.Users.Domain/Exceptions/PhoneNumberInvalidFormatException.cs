using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Domain.Exceptions;

internal class PhoneNumberInvalidFormatException(string value)
    : DomainException($"The phone number has an invalid format. Only digits and an optional leading '+' are allowed. Provided value: {value}")
{
    public string Value { get; } = value;
}
