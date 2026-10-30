using Microsoft.EntityFrameworkCore;
using ParqueSur.Billing.Domain.Entities;
using ParqueSur.Billing.Persistence.Configurations;

namespace ParqueSur.Billing.Persistence;

internal class BillingDbContext(DbContextOptions<BillingDbContext> options) : DbContext(options)
{
    public DbSet<MonthlyCharge> Charges => Set<MonthlyCharge>();
    public DbSet<ChargeLine> ChargeLines => Set<ChargeLine>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentAllocation> PaymentAllocations => Set<PaymentAllocation>();
    public DbSet<BillingPeriod> Periods => Set<BillingPeriod>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(DependencyInjection.Schema);

        builder.ApplyConfiguration(new MonthlyChargeEntityTypeConfiguration());
        builder.ApplyConfiguration(new ChargeLineEntityTypeConfiguration());
        builder.ApplyConfiguration(new PaymentEntityTypeConfiguration());
        builder.ApplyConfiguration(new PaymentAllocationEntityTypeConfiguration());
        builder.ApplyConfiguration(new BillingPeriodEntityTypeConfiguration());
    }
}
