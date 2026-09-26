using ParqueSur.Members.Domain.Constants;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class MinorLastNameMinLengthException(string value)
    : DomainException($"The last name must have at least {MemberConstants.LastNameMinLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
