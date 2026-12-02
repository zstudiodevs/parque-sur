using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Billing.Persistence;
using ParqueSur.Billing.Persistence.Tests;
using ParqueSur.Testing;
using Xunit.Sdk;
using Xunit.v3;

[assembly: AssemblyFixture(typeof(BillingDatabaseFixture))]
// Los tests comparten la base y la vacían al empezar: no pueden correr en paralelo
[assembly: Parallelization(Mode = ParallelMode.None)]

namespace ParqueSur.Billing.Persistence.Tests;

public class BillingDatabaseFixture() : DatabaseFixture(
    "Billing",
    "\"Billing\".\"PaymentAllocations\"",
    "\"Billing\".\"Payments\"",
    "\"Billing\".\"ChargeLines\"",
    "\"Billing\".\"Charges\"",
    "\"Billing\".\"Periods\"")
{
    protected override void AddServices(IServiceCollection services, IConfiguration configuration) =>
        services.AddBillingPersistence(configuration);
}
