using ParqueSur.Shared.Exceptions;
using ParqueSur.Sports.Domain.Constants;

namespace ParqueSur.Sports.Domain.Exceptions;

internal class SportNameMinLengthException(string value)
    : DomainException($"The sport name must have at least {SportConstants.NameMinLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
