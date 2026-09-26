using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Sports.Domain.Exceptions;

internal class SportNameNullOrEmptyException(string value)
    : DomainException($"The sport name cannot be null or empty. Provided value: {value}")
{
    public string Value { get; } = value;
}
