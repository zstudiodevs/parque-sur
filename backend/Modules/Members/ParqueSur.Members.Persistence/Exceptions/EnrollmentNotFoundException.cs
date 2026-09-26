using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Persistence.Exceptions;

internal class EnrollmentNotFoundException(Guid value)
    : NotFoundException($"Enrollment '{value}' was not found.")
{
    public Guid Value { get; } = value;
}
