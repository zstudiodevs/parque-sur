using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

/// <summary>Un plan bonificado solo lo asigna el personal del club: no se ofrece en la autogestión.</summary>
internal class BonifiedPlanCannotBePublicException(bool value)
    : DomainException($"A bonified plan cannot be offered to the public. Provided value: {value}")
{
    public bool Value { get; } = value;
}
