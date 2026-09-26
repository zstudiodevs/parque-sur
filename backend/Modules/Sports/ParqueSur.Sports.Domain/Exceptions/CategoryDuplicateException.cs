using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Sports.Domain.Exceptions;

internal class CategoryDuplicateException(string value)
    : DomainException($"The sport already has a category with this name and gender. Provided value: {value}")
{
    public string Value { get; } = value;
}
