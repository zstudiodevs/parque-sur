using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Domain.Exceptions;

internal class BirthDateInFutureException(DateOnly value)
    : DomainException($"The birth date cannot be in the future. Provided value: {value}")
{
    public DateOnly Value { get; } = value;
}
