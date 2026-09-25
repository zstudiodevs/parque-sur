using ParqueSur.Shared.Exceptions;
using ParqueSur.Users.Domain.Constants;

namespace ParqueSur.Users.Domain.Exceptions;

internal class LastNameMaxLengthException(string value)
    : DomainException($"The last name must have at most {UserConstants.LastNameMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
