using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ParqueSur.Billing.Domain.Constants;
using ParqueSur.Billing.Domain.Entities;

namespace ParqueSur.Billing.Persistence.Configurations;

internal class MonthlyChargeEntityTypeConfiguration : IEntityTypeConfiguration<MonthlyCharge>
{
    public void Configure(EntityTypeBuilder<MonthlyCharge> builder)
    {
        builder.ToTable("Charges");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id)
            .ValueGeneratedNever();
        // Afiliación y titular viven en Members y Users: solo los Id, sin FK entre schemas
        builder.Property(c => c.MembershipId)
            .IsRequired();
        builder.Property(c => c.HolderUserId)
            .IsRequired();
        builder.Property(c => c.Month)
            .IsRequired();
        builder.Property(c => c.DueDate)
            .IsRequired();
        builder.Property(c => c.Total)
            .IsRequired()
            .HasPrecision(BillingConstants.AmountPrecision, BillingConstants.AmountScale);
        builder.Property(c => c.PaidAmount)
            .IsRequired()
            .HasPrecision(BillingConstants.AmountPrecision, BillingConstants.AmountScale);
        builder.Property(c => c.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(BillingConstants.EnumMaxLength);
        builder.Property(c => c.CreatedByUserId)
            .IsRequired(false);
        builder.Property(c => c.VoidReason)
            .IsRequired(false)
            .HasMaxLength(BillingConstants.VoidReasonMaxLength);
        builder.Property(c => c.VoidedAt)
            .IsRequired(false)
            .HasConversion(UtcConverters.Optional);
        builder.Property(c => c.VoidedByUserId)
            .IsRequired(false);
        builder.Property(c => c.ReminderSentAt)
            .IsRequired(false)
            .HasConversion(UtcConverters.Optional);
        builder.Property(c => c.CreatedAt)
            .IsRequired()
            .HasConversion(UtcConverters.Required);
        builder.Property(c => c.UpdatedAt)
            .IsRequired()
            .HasConversion(UtcConverters.Required);
        builder.Ignore(c => c.Balance);

        builder.HasMany(c => c.Lines)
            .WithOne()
            .HasForeignKey(l => l.ChargeId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(c => c.Lines)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Una cuota viva por afiliación y mes (una anulada se puede volver a generar)
        builder.HasIndex(c => new { c.MembershipId, c.Month })
            .IsUnique()
            .HasFilter("\"Status\" <> 'Voided'");
        // Deuda: las cuotas impagas por vencimiento
        builder.HasIndex(c => new { c.Status, c.DueDate });
        builder.HasIndex(c => c.Month);
    }
}

internal class ChargeLineEntityTypeConfiguration : IEntityTypeConfiguration<ChargeLine>
{
    public void Configure(EntityTypeBuilder<ChargeLine> builder)
    {
        builder.ToTable("ChargeLines");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id)
            .ValueGeneratedNever();
        builder.Property(l => l.Position)
            .IsRequired();
        builder.Property(l => l.Kind)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(BillingConstants.EnumMaxLength);
        builder.Property(l => l.Description)
            .IsRequired()
            .HasMaxLength(BillingConstants.LineDescriptionMaxLength);
        builder.Property(l => l.Amount)
            .IsRequired()
            .HasPrecision(BillingConstants.AmountPrecision, BillingConstants.AmountScale);
    }
}

internal class PaymentEntityTypeConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id)
            .ValueGeneratedNever();
        builder.Property(p => p.MembershipId)
            .IsRequired();
        builder.Property(p => p.Amount)
            .IsRequired()
            .HasPrecision(BillingConstants.AmountPrecision, BillingConstants.AmountScale);
        builder.Property(p => p.PaidOn)
            .IsRequired();
        builder.Property(p => p.Method)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(BillingConstants.EnumMaxLength);
        builder.Property(p => p.Note)
            .IsRequired(false)
            .HasMaxLength(BillingConstants.NoteMaxLength);
        builder.Property(p => p.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(BillingConstants.EnumMaxLength);
        builder.Property(p => p.RegisteredByUserId)
            .IsRequired();
        builder.Property(p => p.RegisteredAt)
            .IsRequired()
            .HasConversion(UtcConverters.Required);
        builder.Property(p => p.VoidReason)
            .IsRequired(false)
            .HasMaxLength(BillingConstants.VoidReasonMaxLength);
        builder.Property(p => p.VoidedAt)
            .IsRequired(false)
            .HasConversion(UtcConverters.Optional);
        builder.Property(p => p.VoidedByUserId)
            .IsRequired(false);
        builder.Property(p => p.CreatedAt)
            .IsRequired()
            .HasConversion(UtcConverters.Required);
        builder.Property(p => p.UpdatedAt)
            .IsRequired()
            .HasConversion(UtcConverters.Required);

        builder.HasMany(p => p.Allocations)
            .WithOne()
            .HasForeignKey(a => a.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Allocations)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(p => p.MembershipId);
        builder.HasIndex(p => p.PaidOn);
    }
}

internal class PaymentAllocationEntityTypeConfiguration : IEntityTypeConfiguration<PaymentAllocation>
{
    public void Configure(EntityTypeBuilder<PaymentAllocation> builder)
    {
        builder.ToTable("PaymentAllocations");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id)
            .ValueGeneratedNever();
        builder.Property(a => a.Amount)
            .IsRequired()
            .HasPrecision(BillingConstants.AmountPrecision, BillingConstants.AmountScale);

        // Dentro del mismo schema: la cuota no se borra mientras tenga pagos aplicados
        builder.HasOne<MonthlyCharge>()
            .WithMany()
            .HasForeignKey(a => a.ChargeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal class BillingPeriodEntityTypeConfiguration : IEntityTypeConfiguration<BillingPeriod>
{
    public void Configure(EntityTypeBuilder<BillingPeriod> builder)
    {
        builder.ToTable("Periods");
        // El mes es la clave: dos procesos a la vez no generan el mismo mes dos veces
        builder.HasKey(p => p.Month);
        builder.Property(p => p.Month)
            .ValueGeneratedNever();
        builder.Property(p => p.ChargeCount)
            .IsRequired();
        builder.Property(p => p.GeneratedAt)
            .IsRequired()
            .HasConversion(UtcConverters.Required);
    }
}

/// <summary>
/// Los instantes se guardan en UTC; al leerlos se marcan como tales para que viajen con "Z" y el navegador los muestre
/// en la hora local.
/// </summary>
internal static class UtcConverters
{
    public static readonly ValueConverter<DateTime, DateTime> Required =
        new(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    public static readonly ValueConverter<DateTime?, DateTime?> Optional =
        new(v => v, v => v == null ? v : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc));
}
