using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Sports.Domain.Exceptions;

internal class SportFeeNotRemovableException(DateOnly value)
    : DomainException($"Only fees that have not started yet can be removed. Provided value: {value}")
{
    public DateOnly Value { get; } = value;
}
