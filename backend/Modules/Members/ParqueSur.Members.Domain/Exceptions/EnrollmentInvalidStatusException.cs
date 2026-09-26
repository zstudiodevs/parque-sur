using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Domain.Exceptions;

internal class EnrollmentInvalidStatusException(EnrollmentStatus value)
    : DomainException($"The operation is not allowed in the current enrollment status. Provided value: {value}")
{
    public EnrollmentStatus Value { get; } = value;
}
