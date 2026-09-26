using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Domain.Exceptions;

internal class GenderInvalidException(Gender value)
    : DomainException($"The gender is not valid. Provided value: {value}")
{
    public Gender Value { get; } = value;
}
