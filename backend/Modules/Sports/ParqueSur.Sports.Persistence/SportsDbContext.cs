using Microsoft.EntityFrameworkCore;
using ParqueSur.Sports.Domain.Entities;
using ParqueSur.Sports.Persistence.Configurations;

namespace ParqueSur.Sports.Persistence;

internal class SportsDbContext(DbContextOptions<SportsDbContext> options) : DbContext(options)
{
    public DbSet<Sport> Sports => Set<Sport>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(DependencyInjection.Schema);
        builder.ApplyConfiguration(new SportEntityTypeConfiguration());
        builder.ApplyConfiguration(new CategoryEntityTypeConfiguration());
        builder.ApplyConfiguration(new SportFeeEntityTypeConfiguration());
    }
}
