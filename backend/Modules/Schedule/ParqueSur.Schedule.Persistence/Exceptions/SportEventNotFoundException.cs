using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Schedule.Persistence.Exceptions;

internal class SportEventNotFoundException(Guid value)
    : NotFoundException($"Event '{value}' was not found.")
{
    public Guid Value { get; } = value;
}
