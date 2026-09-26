using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Persistence.Exceptions;

internal class FeeNotFoundException(Guid value)
    : NotFoundException($"Fee '{value}' was not found.")
{
    public Guid Value { get; } = value;
}
