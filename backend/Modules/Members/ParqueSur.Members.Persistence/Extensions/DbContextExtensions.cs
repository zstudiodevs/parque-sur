using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ParqueSur.Members.Persistence.Exceptions;

namespace ParqueSur.Members.Persistence.Extensions;

internal static class DbContextExtensions
{
    // Errores de SQL Server por clave duplicada en un índice único
    private static readonly int[] UniqueViolationErrors = [2601, 2627];

    /// <summary>SaveChanges que traduce las violaciones de índices únicos a un conflicto (409).</summary>
    public static async Task SaveChangesChecked(this MembersDbContext dbContext, CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && UniqueViolationErrors.Contains(sql.Number))
        {
            throw new MembersUniqueConstraintException(sql);
        }
    }
}

/// <summary>Fecha de hoy para vigencias y edades (UTC, como el resto del backend).</summary>
internal static class MembersClock
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);
}
