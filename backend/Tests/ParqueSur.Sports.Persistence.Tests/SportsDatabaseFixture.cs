using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Sports.Persistence;
using ParqueSur.Sports.Persistence.Tests;
using ParqueSur.Testing;
using Xunit.Sdk;
using Xunit.v3;

[assembly: AssemblyFixture(typeof(SportsDatabaseFixture))]
// Los tests comparten la base y la vacían al empezar: no pueden correr en paralelo
[assembly: Parallelization(Mode = ParallelMode.None)]

namespace ParqueSur.Sports.Persistence.Tests;

public class SportsDatabaseFixture()
    : DatabaseFixture("Sports", typeof(SportsDbContext), "[Sports].[SportFees]", "[Sports].[Categories]", "[Sports].[Sports]")
{
    protected override void AddServices(IServiceCollection services, IConfiguration configuration) =>
        services.AddSportsPersistence(configuration);
}
