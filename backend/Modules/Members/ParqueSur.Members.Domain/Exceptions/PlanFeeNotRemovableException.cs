using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class PlanFeeNotRemovableException(DateOnly value)
    : DomainException($"Only fees that have not started yet can be removed. Provided value: {value}")
{
    public DateOnly Value { get; } = value;
}
