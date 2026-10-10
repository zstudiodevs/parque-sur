using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParqueSur.Schedule.Domain.Constants;
using ParqueSur.Schedule.Domain.Entities;

namespace ParqueSur.Schedule.Persistence.Configurations;

internal class TrainingSlotEntityTypeConfiguration : IEntityTypeConfiguration<TrainingSlot>
{
    public void Configure(EntityTypeBuilder<TrainingSlot> builder)
    {
        builder.ToTable("TrainingSlots");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id)
            .ValueGeneratedNever();
        // Deporte y categoría viven en el schema Sports: solo los Id, sin FK entre schemas
        builder.Property(s => s.SportId)
            .IsRequired();
        builder.Property(s => s.CategoryId)
            .IsRequired();
        builder.Property(s => s.DayOfWeek)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(MatchConstants.EnumMaxLength);
        builder.Property(s => s.StartTime)
            .IsRequired();
        builder.Property(s => s.EndTime)
            .IsRequired();
        builder.Property(s => s.Location)
            .IsRequired(false)
            .HasMaxLength(TrainingConstants.LocationMaxLength);
        builder.Property(s => s.CreatedByUserId)
            .IsRequired();
        builder.Property(s => s.CreatedAt)
            .IsRequired()
            .HasConversion(UtcConverters.Required);
        builder.Property(s => s.UpdatedAt)
            .IsRequired()
            .HasConversion(UtcConverters.Required);

        builder.HasMany(s => s.Cancellations)
            .WithOne()
            .HasForeignKey(c => c.SlotId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(s => s.Cancellations)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(s => s.CategoryId);
    }
}

internal class TrainingCancellationEntityTypeConfiguration : IEntityTypeConfiguration<TrainingCancellation>
{
    public void Configure(EntityTypeBuilder<TrainingCancellation> builder)
    {
        builder.ToTable("TrainingCancellations");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id)
            .ValueGeneratedNever();
        builder.Property(c => c.Date)
            .IsRequired();
        builder.Property(c => c.Reason)
            .IsRequired(false)
            .HasMaxLength(TrainingConstants.CancelReasonMaxLength);
        builder.Property(c => c.CancelledByUserId)
            .IsRequired();
        builder.Property(c => c.CancelledAt)
            .IsRequired()
            .HasConversion(UtcConverters.Required);

        // Un día se suspende una sola vez
        builder.HasIndex(c => new { c.SlotId, c.Date })
            .IsUnique();
    }
}
