using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Schedule.Persistence.Exceptions;

internal class TrainingSlotNotFoundException(Guid value)
    : NotFoundException($"Training schedule '{value}' was not found.")
{
    public Guid Value { get; } = value;
}
