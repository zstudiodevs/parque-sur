using ParqueSur.Shared.Exceptions;
using ParqueSur.Users.Domain.Constants;

namespace ParqueSur.Users.Domain.Exceptions;

internal class FirstNameMaxLengthException(string value)
    : DomainException($"The first name must have at most {UserConstants.FirstNameMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
