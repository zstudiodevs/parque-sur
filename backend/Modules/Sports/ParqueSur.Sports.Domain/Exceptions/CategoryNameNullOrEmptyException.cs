using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Sports.Domain.Exceptions;

internal class CategoryNameNullOrEmptyException(string value)
    : DomainException($"The category name cannot be null or empty. Provided value: {value}")
{
    public string Value { get; } = value;
}
