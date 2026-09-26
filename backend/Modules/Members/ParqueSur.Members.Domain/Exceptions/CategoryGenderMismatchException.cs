using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class CategoryGenderMismatchException(CategoryGender value)
    : DomainException($"The category does not accept the member's gender. Provided value: {value}")
{
    public CategoryGender Value { get; } = value;
}
