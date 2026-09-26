using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class CategoryAgeMismatchException(int value)
    : DomainException($"The member's sport age is outside the category age range. Provided value: {value}")
{
    public int Value { get; } = value;
}
