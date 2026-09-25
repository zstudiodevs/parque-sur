using ParqueSur.Shared.Exceptions;
using ParqueSur.Users.Domain.Constants;

namespace ParqueSur.Users.Domain.Exceptions;

internal class PhoneNumberMaxLengthException(string value)
    : DomainException($"The phone number must have at most {UserConstants.PhoneNumberMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
