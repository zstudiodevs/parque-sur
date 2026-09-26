using ParqueSur.Members.Domain.Constants;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class RejectionReasonMaxLengthException(string value)
    : DomainException($"The rejection reason must have at most {MembershipConstants.RejectionReasonMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
