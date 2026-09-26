using ParqueSur.Members.Domain.Constants;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class MinorLastNameMaxLengthException(string value)
    : DomainException($"The last name must have at most {MemberConstants.LastNameMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
