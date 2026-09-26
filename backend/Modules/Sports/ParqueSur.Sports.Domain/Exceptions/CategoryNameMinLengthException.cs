using ParqueSur.Shared.Exceptions;
using ParqueSur.Sports.Domain.Constants;

namespace ParqueSur.Sports.Domain.Exceptions;

internal class CategoryNameMinLengthException(string value)
    : DomainException($"The category name must have at least {CategoryConstants.NameMinLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
