using ParqueSur.Shared.Exceptions;
using ParqueSur.Users.Domain.Constants;

namespace ParqueSur.Users.Domain.Exceptions;

internal class StreetMaxLengthException(string value)
    : DomainException($"The street must have at most {UserConstants.StreetMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
