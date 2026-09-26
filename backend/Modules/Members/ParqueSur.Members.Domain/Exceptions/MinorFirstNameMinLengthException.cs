using ParqueSur.Members.Domain.Constants;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class MinorFirstNameMinLengthException(string value)
    : DomainException($"The first name must have at least {MemberConstants.FirstNameMinLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
