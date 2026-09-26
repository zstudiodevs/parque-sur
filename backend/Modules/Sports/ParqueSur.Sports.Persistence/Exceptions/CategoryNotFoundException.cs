using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Sports.Persistence.Exceptions;

internal class CategoryNotFoundException(Guid categoryId)
    : NotFoundException($"Category '{categoryId}' was not found.")
{
    public Guid Value { get; } = categoryId;
}
