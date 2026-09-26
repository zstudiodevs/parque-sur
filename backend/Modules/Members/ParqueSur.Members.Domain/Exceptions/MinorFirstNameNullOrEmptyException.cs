using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class MinorFirstNameNullOrEmptyException(string value)
    : DomainException($"The first name cannot be null or empty. Provided value: {value}")
{
    public string Value { get; } = value;
}
