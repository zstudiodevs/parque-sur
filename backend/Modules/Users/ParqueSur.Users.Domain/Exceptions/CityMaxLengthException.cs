using ParqueSur.Shared.Exceptions;
using ParqueSur.Users.Domain.Constants;

namespace ParqueSur.Users.Domain.Exceptions;

internal class CityMaxLengthException(string value)
    : DomainException($"The city must have at most {UserConstants.CityMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
