using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Schedule.Persistence.Exceptions;

internal class MatchNotFoundException(Guid value)
    : NotFoundException($"Match '{value}' was not found.")
{
    public Guid Value { get; } = value;
}
