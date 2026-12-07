using Microsoft.EntityFrameworkCore;
using ParqueSur.Schedule.Domain.Entities;
using ParqueSur.Schedule.Persistence.Configurations;

namespace ParqueSur.Schedule.Persistence;

internal class ScheduleDbContext(DbContextOptions<ScheduleDbContext> options) : DbContext(options)
{
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<MatchCallup> Callups => Set<MatchCallup>();
    public DbSet<TrainingSlot> TrainingSlots => Set<TrainingSlot>();
    public DbSet<TrainingCancellation> TrainingCancellations => Set<TrainingCancellation>();
    public DbSet<SportEvent> SportEvents => Set<SportEvent>();
    public DbSet<SportEventCategory> SportEventCategories => Set<SportEventCategory>();
    public DbSet<SportEventResponse> SportEventResponses => Set<SportEventResponse>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(DependencyInjection.Schema);

        builder.ApplyConfiguration(new MatchEntityTypeConfiguration());
        builder.ApplyConfiguration(new MatchCallupEntityTypeConfiguration());
        builder.ApplyConfiguration(new TrainingSlotEntityTypeConfiguration());
        builder.ApplyConfiguration(new TrainingCancellationEntityTypeConfiguration());
        builder.ApplyConfiguration(new SportEventEntityTypeConfiguration());
        builder.ApplyConfiguration(new SportEventCategoryEntityTypeConfiguration());
        builder.ApplyConfiguration(new SportEventResponseEntityTypeConfiguration());
    }
}
