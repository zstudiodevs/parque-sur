using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class IndividualPlanMemberLimitException(int value)
    : DomainException($"An individual plan can only have its holder as member. Provided value: {value}")
{
    public int Value { get; } = value;
}
