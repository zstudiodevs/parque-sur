using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using ParqueSur.Notifications.Application.Email;
using ParqueSur.Notifications.Application.Publishing;
using ParqueSur.Notifications.Contracts.Email;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Notifications.Contracts.Services;
using ParqueSur.Testing;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Notifications.Application.Tests;

/// <summary>Registro de dependencias (no conecta con la BD: resolver un servicio no abre conexiones).</summary>
public class NotificationsApplicationRegistrationTests
{
    private static ServiceProvider Build(Action<IServiceCollection>? before = null, Dictionary<string, string?>? settings = null)
    {
        ServiceCollection services = new();
        services.AddLogging();
        // Lo registra Users (en la API, antes)
        services.AddScoped(_ => Substitute.For<IUserDirectory>());
        before?.Invoke(services);
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(DatabaseFixture.CreateConfiguration(DatabaseFixture.BuildConnectionString("ParqueSur_NoSeUsa")))
            .AddInMemoryCollection(settings ?? [])
            .Build();
        services.AddNotificationsApplication(configuration);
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

    [Fact]
    public void Email_WithoutConfiguration_OnlyLogs()
    {
        using var provider = Build();

        Assert.IsType<LogEmailTransport>(provider.GetRequiredService<IEmailTransport>());
        Assert.Contains(provider.GetServices<IHostedService>(), s => s is EmailDispatcher);
    }

    [Theory]
    [InlineData("Email:Smtp:Host", "smtp.parquesur.test")]
    [InlineData("Email:PickupDirectory", "App_Data/emails")]
    public void Email_WithServerOrFolder_UsesSmtp(string key, string value)
    {
        using var provider = Build(settings: new() { [key] = value });

        Assert.IsType<SmtpEmailTransport>(provider.GetRequiredService<IEmailTransport>());
    }

    [Fact]
    public void Email_TransportRegisteredBefore_IsKept()
    {
        var transport = Substitute.For<IEmailTransport>();
        using var provider = Build(services => services.AddSingleton(transport));

        Assert.Same(transport, provider.GetRequiredService<IEmailTransport>());
    }

    [Fact]
    public void Email_SenderIsTheQueueTheDispatcherReads()
    {
        using var provider = Build();

        Assert.Same(provider.GetRequiredService<EmailQueue>(), provider.GetRequiredService<IEmailSender>());
    }
}
