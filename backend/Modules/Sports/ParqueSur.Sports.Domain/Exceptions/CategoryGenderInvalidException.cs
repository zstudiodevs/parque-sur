using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Sports.Domain.Exceptions;

internal class CategoryGenderInvalidException(CategoryGender value)
    : DomainException($"The category gender is not valid. Provided value: {value}")
{
    public CategoryGender Value { get; } = value;
}
