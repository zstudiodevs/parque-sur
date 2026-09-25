using ParqueSur.Shared.Exceptions;
using ParqueSur.Users.Domain.Constants;

namespace ParqueSur.Users.Domain.Exceptions;

internal class AddressMaxLengthException(string value)
    : DomainException($"The address must have at most {UserConstants.AddressMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
