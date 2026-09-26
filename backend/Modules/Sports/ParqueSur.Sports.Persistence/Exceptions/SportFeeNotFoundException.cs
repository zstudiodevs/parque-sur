using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Sports.Persistence.Exceptions;

internal class SportFeeNotFoundException(Guid feeId)
    : NotFoundException($"Sport fee '{feeId}' was not found.")
{
    public Guid Value { get; } = feeId;
}
