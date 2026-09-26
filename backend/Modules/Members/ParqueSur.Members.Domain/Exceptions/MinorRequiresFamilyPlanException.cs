using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class MinorRequiresFamilyPlanException(PlanKind value)
    : DomainException($"Members without an account can only be added to a family plan. Provided value: {value}")
{
    public PlanKind Value { get; } = value;
}
