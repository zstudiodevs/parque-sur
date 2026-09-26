using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class PlanFeeValidFromException(DateOnly value)
    : DomainException($"A new fee must start after the latest existing fee. Provided value: {value}")
{
    public DateOnly Value { get; } = value;
}
