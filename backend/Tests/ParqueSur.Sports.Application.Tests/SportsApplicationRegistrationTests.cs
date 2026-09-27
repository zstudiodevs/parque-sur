using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Sports.Contracts.Catalog;
using ParqueSur.Sports.Contracts.Services;
using ParqueSur.Testing;

namespace ParqueSur.Sports.Application.Tests;

/// <summary>Registro de dependencias (no conecta con la BD: resolver un servicio no abre conexiones).</summary>
public class SportsApplicationRegistrationTests
{
    [Fact]
    public void AddSportsApplication_RegistersServiceAndPersistence()
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSportsApplication(DatabaseFixture.CreateConfiguration(DatabaseFixture.BuildConnectionString("ParqueSur_NoSeUsa")));
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetService<ISportsService>());
        Assert.NotNull(scope.ServiceProvider.GetService<ISportsCatalog>());
    }
}
