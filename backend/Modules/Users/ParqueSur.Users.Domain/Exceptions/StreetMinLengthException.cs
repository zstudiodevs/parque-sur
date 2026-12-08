using ParqueSur.Shared.Exceptions;
using ParqueSur.Users.Domain.Constants;

namespace ParqueSur.Users.Domain.Exceptions;

internal class StreetMinLengthException(string value)
    : DomainException($"The street must have at least {UserConstants.StreetMinLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
