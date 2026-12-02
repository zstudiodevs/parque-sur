using Microsoft.EntityFrameworkCore;
using ParqueSur.Members.Persistence.Exceptions;
using ParqueSur.Shared.Infrastructure.Persistence;

namespace ParqueSur.Members.Persistence.Extensions;

internal static class DbContextExtensions
{
    /// <summary>SaveChanges que traduce las violaciones de índices únicos a un conflicto (409).</summary>
    public static async Task SaveChangesChecked(this MembersDbContext dbContext, CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new MembersUniqueConstraintException(ex.InnerException!);
        }
    }
}
