using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Persistence.Exceptions;

internal class MemberNotFoundException(Guid value)
    : NotFoundException($"Member '{value}' was not found.")
{
    public Guid Value { get; } = value;
}
