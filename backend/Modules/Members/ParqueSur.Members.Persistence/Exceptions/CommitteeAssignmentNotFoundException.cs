using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Persistence.Exceptions;

internal class CommitteeAssignmentNotFoundException(Guid value)
    : NotFoundException($"Committee assignment '{value}' was not found.")
{
    public Guid Value { get; } = value;
}
