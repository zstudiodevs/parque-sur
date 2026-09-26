using ParqueSur.Members.Domain.Constants;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class MinorFirstNameMaxLengthException(string value)
    : DomainException($"The first name must have at most {MemberConstants.FirstNameMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
