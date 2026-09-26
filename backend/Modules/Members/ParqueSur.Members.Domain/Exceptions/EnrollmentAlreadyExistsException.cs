using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class EnrollmentAlreadyExistsException(Guid value)
    : DomainException($"The member already has an enrollment in this sport. Provided value: {value}")
{
    public Guid Value { get; } = value;
}
