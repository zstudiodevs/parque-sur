using ParqueSur.Shared.Exceptions;
using ParqueSur.Users.Domain.Constants;

namespace ParqueSur.Users.Domain.Exceptions;

internal class BirthDateTooOldException(DateOnly value)
    : DomainException($"The birth date cannot be before {UserConstants.MinBirthDate:yyyy-MM-dd}. Provided value: {value}")
{
    public DateOnly Value { get; } = value;
}
