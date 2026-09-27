using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using ParqueSur.Shared.Time;

namespace ParqueSur.Shared.Infrastructure;

/// <summary>
/// Pone los campos de auditoría con el reloj del club al guardar: <c>CreatedAt</c> en las filas nuevas y
/// <c>UpdatedAt</c> en las nuevas y las modificadas (la última modificación de esa fila). Las entidades que no los
/// tienen se ignoran. Los hechos del negocio (aprobación, baja, revisión…) no son auditoría: los fija el dominio.
/// </summary>
public sealed class AuditTimestampsInterceptor(ClubClock clock) : SaveChangesInterceptor
{
    public const string CreatedAt = nameof(CreatedAt);
    public const string UpdatedAt = nameof(UpdatedAt);

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Stamp(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Stamp(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void Stamp(DbContext? context)
    {
        if (context is null)
            return;

        var now = clock.UtcNow;
        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State == EntityState.Added && entry.Metadata.FindProperty(CreatedAt) is not null)
                entry.Property(CreatedAt).CurrentValue = now;
            if (entry.State is EntityState.Added or EntityState.Modified && entry.Metadata.FindProperty(UpdatedAt) is not null)
                entry.Property(UpdatedAt).CurrentValue = now;
        }
    }
}
