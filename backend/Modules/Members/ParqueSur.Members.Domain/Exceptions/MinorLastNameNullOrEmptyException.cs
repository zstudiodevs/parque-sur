using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class MinorLastNameNullOrEmptyException(string value)
    : DomainException($"The last name cannot be null or empty. Provided value: {value}")
{
    public string Value { get; } = value;
}
