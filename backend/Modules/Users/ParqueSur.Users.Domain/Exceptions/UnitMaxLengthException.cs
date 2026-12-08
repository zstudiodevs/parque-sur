using ParqueSur.Shared.Exceptions;
using ParqueSur.Users.Domain.Constants;

namespace ParqueSur.Users.Domain.Exceptions;

internal class UnitMaxLengthException(string value)
    : DomainException($"The unit must have at most {UserConstants.UnitMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
