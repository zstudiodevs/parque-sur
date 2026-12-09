using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using ParqueSur.Members.Contracts.Directory;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Schedule.Contracts.Services;
using ParqueSur.Sports.Contracts.Catalog;
using ParqueSur.Testing;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Schedule.Application.Tests;

/// <summary>Registro de dependencias (no conecta con la BD: resolver un servicio no abre conexiones).</summary>
public class ScheduleApplicationRegistrationTests
{
    [Fact]
    public void AddScheduleApplication_RegistersServices()
    {
        ServiceCollection services = new();
        services.AddLogging();
        // Los aportan los módulos Users, Sports, Members y Notifications
        services.AddScoped(_ => Substitute.For<IUserDirectory>());
        services.AddScoped(_ => Substitute.For<ISportsCatalog>());
        services.AddScoped(_ => Substitute.For<IMembersDirectory>());
        services.AddScoped(_ => Substitute.For<INotificationPublisher>());
        services.AddScheduleApplication(DatabaseFixture.CreateConfiguration(DatabaseFixture.BuildConnectionString("ParqueSur_NoSeUsa")));
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetService<IMatchesService>());
        Assert.NotNull(scope.ServiceProvider.GetService<ISportEventsService>());
    }
}
