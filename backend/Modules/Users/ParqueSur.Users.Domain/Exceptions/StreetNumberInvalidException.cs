using ParqueSur.Shared.Exceptions;
using ParqueSur.Users.Domain.Constants;

namespace ParqueSur.Users.Domain.Exceptions;

internal class StreetNumberInvalidException(string value)
    : DomainException($"The street number must have 1 to {UserConstants.StreetNumberMaxLength} digits, or be S/N. Provided value: {value}")
{
    public string Value { get; } = value;
}
