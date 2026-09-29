using Microsoft.EntityFrameworkCore;
using ParqueSur.Schedule.Domain.Entities;
using ParqueSur.Schedule.Persistence.Configurations;

namespace ParqueSur.Schedule.Persistence;

internal class ScheduleDbContext(DbContextOptions<ScheduleDbContext> options) : DbContext(options)
{
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<MatchCallup> Callups => Set<MatchCallup>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(DependencyInjection.Schema);

        builder.ApplyConfiguration(new MatchEntityTypeConfiguration());
        builder.ApplyConfiguration(new MatchCallupEntityTypeConfiguration());
    }
}
