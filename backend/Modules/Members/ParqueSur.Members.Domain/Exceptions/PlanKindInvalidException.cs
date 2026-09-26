using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class PlanKindInvalidException(PlanKind value)
    : DomainException($"The plan kind is not valid. Provided value: {value}")
{
    public PlanKind Value { get; } = value;
}
