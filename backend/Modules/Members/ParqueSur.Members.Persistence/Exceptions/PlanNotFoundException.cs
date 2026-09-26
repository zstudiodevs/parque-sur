using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Persistence.Exceptions;

internal class PlanNotFoundException(Guid value)
    : NotFoundException($"Plan '{value}' was not found.")
{
    public Guid Value { get; } = value;
}
