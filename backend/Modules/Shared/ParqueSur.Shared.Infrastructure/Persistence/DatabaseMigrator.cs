using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ParqueSur.Shared.Infrastructure.Persistence;

/// <summary>
/// Aplica las migraciones pendientes de cada <see cref="DbContext"/> registrado (cada módulo en su schema, con su
/// historial). Lo usan el <c>ParqueSur.Migrator</c>, la API con <c>Database:MigrateOnStartup</c> y los tests.
/// </summary>
public static partial class DatabaseMigrator
{
    /// <summary>Clave de configuración: la API migra la base al arrancar, antes de atender pedidos (Render).</summary>
    public const string MigrateOnStartupKey = "Database:MigrateOnStartup";

    public const int DefaultMaxAttempts = 10;

    /// <summary>Los <see cref="DbContext"/> registrados, en el orden en que se registraron.</summary>
    public static IReadOnlyList<Type> DbContextTypes(IServiceCollection services) =>
        [.. services.Select(d => d.ServiceType).Where(t => typeof(DbContext).IsAssignableFrom(t)).Distinct()];

    /// <summary>
    /// Migra cada contexto en un scope propio. Si PostgreSQL todavía no acepta conexiones, reintenta hasta
    /// <paramref name="maxAttempts"/> veces; cualquier otro error (o el último intento) se propaga.
    /// </summary>
    public static async Task MigrateAsync(
        IServiceProvider services, IEnumerable<Type> contextTypes, ILogger logger, CancellationToken cancellationToken,
        int maxAttempts = DefaultMaxAttempts, TimeSpan? retryDelay = null)
    {
        var count = 0;
        foreach (var contextType in contextTypes)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await using var scope = services.CreateAsyncScope();
                    var context = (DbContext)scope.ServiceProvider.GetRequiredService(contextType);
                    var pending = (await context.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
                    LogPendingMigrations(logger, contextType.Name, pending.Count, string.Join(", ", pending));
                    await context.Database.MigrateAsync(cancellationToken);
                    break;
                }
                catch (NpgsqlException ex) when (attempt < maxAttempts)
                {
                    // PostgreSQL puede tardar en aceptar conexiones aunque el servidor ya esté arriba
                    LogDatabaseNotReady(logger, contextType.Name, attempt, maxAttempts, ex);
                    await Task.Delay(retryDelay ?? TimeSpan.FromSeconds(3), cancellationToken);
                }
            }
            count++;
        }

        LogMigrationsApplied(logger, count);
    }

    [LoggerMessage(EventId = 12003, Level = LogLevel.Information, Message = "{Context}: {Count} pending migrations {Migrations}")]
    private static partial void LogPendingMigrations(ILogger logger, string context, int count, string migrations);

    [LoggerMessage(EventId = 12004, Level = LogLevel.Warning, Message = "{Context}: database not ready (attempt {Attempt}/{Max})")]
    private static partial void LogDatabaseNotReady(ILogger logger, string context, int attempt, int max, Exception exception);

    [LoggerMessage(EventId = 12005, Level = LogLevel.Information, Message = "Migrations applied for {Count} contexts")]
    private static partial void LogMigrationsApplied(ILogger logger, int count);
}
