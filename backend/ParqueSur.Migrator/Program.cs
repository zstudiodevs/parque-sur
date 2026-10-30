using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ParqueSur.Billing.Persistence;
using ParqueSur.Members.Persistence;
using ParqueSur.Notifications.Persistence;
using ParqueSur.Schedule.Persistence;
using ParqueSur.Sports.Persistence;
using ParqueSur.Users.Persistence;

// Aplica las migraciones pendientes de cada módulo (cada uno en su schema, con su historial) y termina.
// Configuración: ConnectionStrings__DefaultConnection (variables de entorno). Código de salida 0 si todo salió bien.
var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddUsersPersistence(builder.Configuration);
builder.Services.AddSportsPersistence(builder.Configuration);
builder.Services.AddMembersPersistence(builder.Configuration);
builder.Services.AddNotificationsPersistence(builder.Configuration);
builder.Services.AddSchedulePersistence(builder.Configuration);
builder.Services.AddBillingPersistence(builder.Configuration);
var contextTypes = builder.Services
    .Select(d => d.ServiceType)
    .Where(t => typeof(DbContext).IsAssignableFrom(t))
    .Distinct()
    .ToList();

using var host = builder.Build();
var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("ParqueSur.Migrator");

const int maxAttempts = 10;
foreach (var contextType in contextTypes)
{
    for (var attempt = 1; ; attempt++)
    {
        try
        {
            using var scope = host.Services.CreateScope();
            var context = (DbContext)scope.ServiceProvider.GetRequiredService(contextType);
            var pending = (await context.Database.GetPendingMigrationsAsync()).ToList();
            logger.LogInformation("{Context}: {Count} pending migrations {Migrations}", contextType.Name, pending.Count, pending);
            await context.Database.MigrateAsync();
            break;
        }
        catch (SqlException ex) when (attempt < maxAttempts)
        {
            // SQL Server puede tardar en aceptar conexiones aunque el contenedor ya esté arriba
            logger.LogWarning(ex, "{Context}: database not ready (attempt {Attempt}/{Max})", contextType.Name, attempt, maxAttempts);
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
    }
}

logger.LogInformation("Migrations applied for {Count} contexts", contextTypes.Count);
