using Microsoft.EntityFrameworkCore;
using ParqueSur.Notifications.Domain.Entities;
using ParqueSur.Notifications.Persistence.Configurations;

namespace ParqueSur.Notifications.Persistence;

internal class NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : DbContext(options)
{
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(DependencyInjection.Schema);

        builder.ApplyConfiguration(new NotificationEntityTypeConfiguration());
    }
}
