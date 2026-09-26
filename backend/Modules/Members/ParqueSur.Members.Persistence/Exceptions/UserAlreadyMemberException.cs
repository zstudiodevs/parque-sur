using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Persistence.Exceptions;

internal class UserAlreadyMemberException(Guid value)
    : ConflictException($"User '{value}' already belongs to a membership.")
{
    public Guid Value { get; } = value;
}
