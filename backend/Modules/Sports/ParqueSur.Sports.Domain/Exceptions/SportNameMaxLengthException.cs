using ParqueSur.Shared.Exceptions;
using ParqueSur.Sports.Domain.Constants;

namespace ParqueSur.Sports.Domain.Exceptions;

internal class SportNameMaxLengthException(string value)
    : DomainException($"The sport name must have at most {SportConstants.NameMaxLength} characters. Provided value: {value}")
{
    public string Value { get; } = value;
}
