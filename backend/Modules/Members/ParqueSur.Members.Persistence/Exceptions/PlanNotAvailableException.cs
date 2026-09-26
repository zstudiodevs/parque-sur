using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Members.Persistence.Exceptions;

internal class PlanNotAvailableException(Guid value)
    : PersistenceException($"Plan '{value}' is not available for this operation.")
{
    public Guid Value { get; } = value;
}
