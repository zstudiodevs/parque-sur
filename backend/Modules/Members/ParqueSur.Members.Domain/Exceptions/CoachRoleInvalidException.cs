using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class CoachRoleInvalidException(CoachRole value)
    : DomainException($"The coach role is not valid. Provided value: {value}")
{
    public CoachRole Value { get; } = value;
}
