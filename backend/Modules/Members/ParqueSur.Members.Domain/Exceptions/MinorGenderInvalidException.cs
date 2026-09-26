using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class MinorGenderInvalidException(Gender value)
    : DomainException($"The gender is not valid. Provided value: {value}")
{
    public Gender Value { get; } = value;
}
