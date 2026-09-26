using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class MinorBirthDateInFutureException(DateOnly value)
    : DomainException($"The birth date cannot be in the future. Provided value: {value}")
{
    public DateOnly Value { get; } = value;
}
