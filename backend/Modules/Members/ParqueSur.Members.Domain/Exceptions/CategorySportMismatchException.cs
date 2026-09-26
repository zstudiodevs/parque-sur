using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class CategorySportMismatchException(Guid value)
    : DomainException($"The new category belongs to another sport. Provided value: {value}")
{
    public Guid Value { get; } = value;
}
