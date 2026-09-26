using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class CategoryNotAvailableException(Guid value)
    : DomainException($"The category or its sport is not active. Provided value: {value}")
{
    public Guid Value { get; } = value;
}
