using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using ParqueSur.Notifications.Application.Email;
using ParqueSur.Notifications.Application.Publishing;
using ParqueSur.Notifications.Application.WhatsApp;
using ParqueSur.Notifications.Contracts.Channels;
using ParqueSur.Notifications.Contracts.Email;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Notifications.Contracts.Services;
using ParqueSur.Notifications.Contracts.WhatsApp;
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

    [Theory]
    [InlineData("Brevo")]
    [InlineData(" brevo ")]
    public void Email_WithBrevo_UsesItsApiEvenWithSmtp(string provider)
    {
        using var services = Build(settings: new()
        {
            ["Email:Provider"] = provider,
            ["Email:ApiKey"] = "clave-de-prueba",
            ["Email:Smtp:Host"] = "smtp.parquesur.test",
        });

        Assert.IsType<BrevoEmailTransport>(services.GetRequiredService<IEmailTransport>());
    }

    [Fact]
    public void Email_BrevoWithoutApiKey_Throws()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => Build(settings: new() { ["Email:Provider"] = "Brevo" }));

        Assert.Contains("Email:ApiKey", ex.Message);
    }

    [Fact]
    public void Email_UnknownProvider_Throws()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => Build(settings: new()
        {
            ["Email:Provider"] = "Resend",
            ["Email:ApiKey"] = "clave-de-prueba",
        }));

        Assert.Contains("Resend", ex.Message);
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

    // --- Canales ------------------------------------------------------------------------------------------

    [Fact]
    public void Channels_OffByDefault_NothingSendsWhatsApp()
    {
        using var provider = Build();

        Assert.Equal(new NotificationChannels(Email: false, WhatsApp: false), provider.GetRequiredService<NotificationChannels>());
        Assert.Null(provider.GetService<IWhatsAppTransport>());
        Assert.DoesNotContain(provider.GetServices<IHostedService>(), s => s is WhatsAppDispatcher);
        // El email de recuperar la contraseña sale igual
        Assert.Contains(provider.GetServices<IHostedService>(), s => s is EmailDispatcher);
    }

    [Fact]
    public void Channels_ReadFromTheConfiguration()
    {
        using var provider = Build(settings: new()
        {
            [NotificationChannels.EmailKey] = "true",
            [NotificationChannels.WhatsAppKey] = "true",
        });

        Assert.Equal(new NotificationChannels(Email: true, WhatsApp: true), provider.GetRequiredService<NotificationChannels>());
    }

    [Fact]
    public void WhatsApp_On_WithoutFolder_OnlyLogs()
    {
        using var provider = Build(settings: new() { [NotificationChannels.WhatsAppKey] = "true" });

        Assert.IsType<LogWhatsAppTransport>(provider.GetRequiredService<IWhatsAppTransport>());
        Assert.Contains(provider.GetServices<IHostedService>(), s => s is WhatsAppDispatcher);
    }

    [Fact]
    public void WhatsApp_On_WithFolder_WritesFiles()
    {
        using var provider = Build(settings: new()
        {
            [NotificationChannels.WhatsAppKey] = "true",
            ["WhatsApp:PickupDirectory"] = "App_Data/whatsapp",
        });

        Assert.IsType<FileWhatsAppTransport>(provider.GetRequiredService<IWhatsAppTransport>());
    }

    [Fact]
    public void WhatsApp_TransportRegisteredBefore_IsKept()
    {
        var transport = Substitute.For<IWhatsAppTransport>();
        using var provider = Build(services => services.AddSingleton(transport), new() { [NotificationChannels.WhatsAppKey] = "true" });

        Assert.Same(transport, provider.GetRequiredService<IWhatsAppTransport>());
    }
}
