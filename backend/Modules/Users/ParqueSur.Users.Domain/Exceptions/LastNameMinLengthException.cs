using ParqueSur.Shared.Exceptions;
using ParqueSur.Users.Domain.Constants;

namespace ParqueSur.Users.Domain.Exceptions;

internal class LastNameMinLengthException(string value)
    : DomainException($"The last name must have at least {UserConstants.LastNameMinLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
