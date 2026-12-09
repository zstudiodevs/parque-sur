using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Members.Application.Notifications;
using ParqueSur.Members.Application.Services;
using ParqueSur.Members.Contracts.Billing;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Members.Persistence;

namespace ParqueSur.Members.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Requiere los módulos Users (IUserDirectory), Sports (ISportsCatalog) y Notifications (INotificationPublisher)
    /// registrados.
    /// </summary>
    public static IServiceCollection AddMembersApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMembersPersistence(configuration);

        services.AddScoped<MembershipEnricher>();
        services.AddScoped<MembersNotifier>();
        services.AddScoped<IPlansService, PlansService>();
        services.AddScoped<IMembershipsService, MembershipsService>();
        services.AddScoped<IEnrollmentsService, EnrollmentsService>();
        services.AddScoped<ICoachesService, CoachesService>();
        services.AddScoped<ICommitteesService, CommitteesService>();
        services.AddScoped<IMembershipFees, MembershipFees>();
        return services;
    }
}
