using ParqueSur.Shared.Exceptions;
using ParqueSur.Users.Domain.Constants;

namespace ParqueSur.Users.Domain.Exceptions;

internal class FirstNameMinLengthException(string value)
    : DomainException($"The first name must have at least {UserConstants.FirstNameMinLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
