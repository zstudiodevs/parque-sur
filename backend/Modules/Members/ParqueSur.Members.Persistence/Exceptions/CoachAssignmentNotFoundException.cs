using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Persistence.Exceptions;

internal class CoachAssignmentNotFoundException(Guid value)
    : NotFoundException($"Coach assignment '{value}' was not found.")
{
    public Guid Value { get; } = value;
}
