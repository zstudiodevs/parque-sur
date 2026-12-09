using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Schedule.Persistence;
using ParqueSur.Schedule.Persistence.Tests;
using ParqueSur.Testing;
using Xunit.Sdk;
using Xunit.v3;

[assembly: AssemblyFixture(typeof(ScheduleDatabaseFixture))]
// Los tests comparten la base y la vacían al empezar: no pueden correr en paralelo
[assembly: Parallelization(Mode = ParallelMode.None)]

namespace ParqueSur.Schedule.Persistence.Tests;

public class ScheduleDatabaseFixture() : DatabaseFixture(
    "Schedule",
    "\"Schedule\".\"SportEventResponses\"",
    "\"Schedule\".\"SportEventCategories\"",
    "\"Schedule\".\"SportEvents\"",
    "\"Schedule\".\"TrainingCancellations\"",
    "\"Schedule\".\"TrainingSlots\"",
    "\"Schedule\".\"MatchCallups\"",
    "\"Schedule\".\"Matches\"")
{
    protected override void AddServices(IServiceCollection services, IConfiguration configuration) =>
        services.AddSchedulePersistence(configuration);
}
