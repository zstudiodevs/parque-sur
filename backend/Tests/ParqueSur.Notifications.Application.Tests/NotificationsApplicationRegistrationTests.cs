using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using ParqueSur.Notifications.Application.Publishing;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Notifications.Contracts.Services;
using ParqueSur.Testing;

namespace ParqueSur.Notifications.Application.Tests;

/// <summary>Registro de dependencias (no conecta con la BD: resolver un servicio no abre conexiones).</summary>
public class NotificationsApplicationRegistrationTests
{
    private static ServiceProvider Build(Action<IServiceCollection>? before = null)
    {
        ServiceCollection services = new();
        services.AddLogging();
        before?.Invoke(services);
        services.AddNotificationsApplication(DatabaseFixture.CreateConfiguration(DatabaseFixture.BuildConnectionString("ParqueSur_NoSeUsa")));
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    [Fact]
    public void AddNotificationsApplication_RegistersServices()
    {
        using var provider = Build();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetService<INotificationsService>());
        Assert.NotNull(scope.ServiceProvider.GetService<INotificationPublisher>());
    }

    [Fact]
    public void WithoutPusher_UsesOneThatDoesNothing()
    {
        using var provider = Build();

        Assert.IsType<NullNotificationPusher>(provider.GetRequiredService<INotificationPusher>());
    }

    [Fact]
    public void PusherRegisteredBefore_IsKept()
    {
        var pusher = Substitute.For<INotificationPusher>();
        using var provider = Build(services => services.AddSingleton(pusher));

        Assert.Same(pusher, provider.GetRequiredService<INotificationPusher>());
    }
}
