using ParqueSur.Shared.Exceptions;
using ParqueSur.Sports.Domain.Constants;

namespace ParqueSur.Sports.Domain.Exceptions;

internal class CategoryNameMaxLengthException(string value)
    : DomainException($"The category name must have at most {CategoryConstants.NameMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
