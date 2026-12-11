using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class EnrollmentNotBonifiedException(Guid value)
    : DomainException($"The enrollment is not bonified. Provided value: {value}")
{
    public Guid Value { get; } = value;
}
