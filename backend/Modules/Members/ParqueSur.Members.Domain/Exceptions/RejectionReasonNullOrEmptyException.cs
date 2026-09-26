using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class RejectionReasonNullOrEmptyException(string value)
    : DomainException($"A rejection reason is required. Provided value: {value}")
{
    public string Value { get; } = value;
}
