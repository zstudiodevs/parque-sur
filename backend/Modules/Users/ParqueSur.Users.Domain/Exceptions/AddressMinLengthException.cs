using ParqueSur.Shared.Exceptions;
using ParqueSur.Users.Domain.Constants;

namespace ParqueSur.Users.Domain.Exceptions;

internal class AddressMinLengthException(string value)
    : DomainException($"The address must have at least {UserConstants.AddressMinLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
