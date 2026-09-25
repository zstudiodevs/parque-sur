using ParqueSur.Shared.Exceptions;
using ParqueSur.Users.Domain.Constants;

namespace ParqueSur.Users.Domain.Exceptions;

internal class EmailMaxLengthException(string value)
    : DomainException($"The email must have at most {UserConstants.EmailMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
