using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ParqueSur.Billing.Persistence;
using ParqueSur.Members.Persistence;
using ParqueSur.Notifications.Persistence;
using ParqueSur.Schedule.Persistence;
using ParqueSur.Shared.Infrastructure.Persistence;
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
var contextTypes = DatabaseMigrator.DbContextTypes(builder.Services);

using var host = builder.Build();
var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("ParqueSur.Migrator");
await DatabaseMigrator.MigrateAsync(host.Services, contextTypes, logger, CancellationToken.None);
