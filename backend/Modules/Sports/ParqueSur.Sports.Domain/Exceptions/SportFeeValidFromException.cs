using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Sports.Domain.Exceptions;

internal class SportFeeValidFromException(DateOnly value)
    : DomainException($"A new fee must start after the latest existing fee. Provided value: {value}")
{
    public DateOnly Value { get; } = value;
}
