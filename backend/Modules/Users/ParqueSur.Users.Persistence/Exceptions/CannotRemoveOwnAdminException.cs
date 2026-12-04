using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Persistence.Exceptions;

/// <summary>Un Admin no puede quitarse su propio rol Admin (así siempre queda al menos uno).</summary>
internal class CannotRemoveOwnAdminException(Guid userId)
    : PersistenceException($"User '{userId}' cannot remove their own Admin role.")
{
    public Guid Value { get; } = userId;
}
