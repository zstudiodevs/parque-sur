using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Notifications.Persistence;
using ParqueSur.Notifications.Persistence.Tests;
using ParqueSur.Testing;
using Xunit.Sdk;
using Xunit.v3;

[assembly: AssemblyFixture(typeof(NotificationsDatabaseFixture))]
// Los tests comparten la base y la vacían al empezar: no pueden correr en paralelo
[assembly: Parallelization(Mode = ParallelMode.None)]

namespace ParqueSur.Notifications.Persistence.Tests;

public class NotificationsDatabaseFixture() : DatabaseFixture(
    "Notifications",
    "\"Notifications\".\"Notifications\"")
{
    protected override void AddServices(IServiceCollection services, IConfiguration configuration) =>
        services.AddNotificationsPersistence(configuration);
}
