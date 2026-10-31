using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Billing.Application.Jobs;
using ParqueSur.Billing.Application.Notifications;
using ParqueSur.Billing.Application.Services;
using ParqueSur.Billing.Contracts.Services;
using ParqueSur.Billing.Persistence;
using ParqueSur.Shared.Infrastructure.Jobs;

namespace ParqueSur.Billing.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Requiere los módulos Users (IUserDirectory), Members (IMembershipFees) y Notifications (INotificationPublisher)
    /// registrados.
    /// </summary>
    public static IServiceCollection AddBillingApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddBillingPersistence(configuration);

        services.AddScoped<BillingNotifier>();
        services.AddScoped<IBillingService, BillingService>();
        services.AddRecurringJob<MonthlyChargesJob>(configuration, MonthlyChargesJob.Interval);
        services.AddRecurringJob<DuesRemindersJob>(configuration, DuesRemindersJob.Interval);
        return services;
    }
}
