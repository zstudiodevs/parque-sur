using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class HolderCannotBeRemovedException(Guid value)
    : DomainException($"The holder cannot be removed from the membership. Provided value: {value}")
{
    public Guid Value { get; } = value;
}
