using ParqueSur.Shared.Exceptions;
using ParqueSur.Users.Domain.Constants;

namespace ParqueSur.Users.Domain.Exceptions;

internal class PhoneNumberMinLengthException(string value)
    : DomainException($"The phone number must have at least {UserConstants.PhoneNumberMinLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
