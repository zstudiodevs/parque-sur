using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class EnrollmentAlreadyBonifiedException(Guid value)
    : DomainException($"The enrollment is already bonified. Provided value: {value}")
{
    public Guid Value { get; } = value;
}
