using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParqueSur.Schedule.Domain.Constants;
using ParqueSur.Schedule.Domain.Entities;

namespace ParqueSur.Schedule.Persistence.Configurations;

internal class MatchEntityTypeConfiguration : IEntityTypeConfiguration<Match>
{
    public void Configure(EntityTypeBuilder<Match> builder)
    {
        builder.ToTable("Matches");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id)
            .ValueGeneratedNever();
        // Deporte y categoría viven en el schema Sports: solo los Id, sin FK entre schemas
        builder.Property(m => m.SportId)
            .IsRequired();
        builder.Property(m => m.CategoryId)
            .IsRequired();
        builder.Property(m => m.StartsAt)
            .IsRequired()
            .HasConversion(UtcConverters.Required);
        builder.Property(m => m.MeetAt)
            .IsRequired(false)
            .HasConversion(UtcConverters.Optional);
        builder.Property(m => m.Opponent)
            .IsRequired()
            .HasMaxLength(MatchConstants.OpponentMaxLength);
        builder.Property(m => m.IsHome)
            .IsRequired();
        builder.Property(m => m.Location)
            .IsRequired(false)
            .HasMaxLength(MatchConstants.LocationMaxLength);
        builder.Property(m => m.Notes)
            .IsRequired(false)
            .HasMaxLength(MatchConstants.NotesMaxLength);
        builder.Property(m => m.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(MatchConstants.EnumMaxLength);
        builder.Property(m => m.CancelledAt)
            .IsRequired(false)
            .HasConversion(UtcConverters.Optional);
        builder.Property(m => m.ReminderSentAt)
            .IsRequired(false)
            .HasConversion(UtcConverters.Optional);
        builder.Property(m => m.CreatedByUserId)
            .IsRequired();
        builder.Property(m => m.CreatedAt)
            .IsRequired()
            .HasConversion(UtcConverters.Required);
        builder.Property(m => m.UpdatedAt)
            .IsRequired()
            .HasConversion(UtcConverters.Required);

        builder.HasMany(m => m.Callups)
            .WithOne()
            .HasForeignKey(c => c.MatchId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(m => m.Callups)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Partidos de una categoría por fecha (listado del entrenador y agenda)
        builder.HasIndex(m => new { m.CategoryId, m.StartsAt });
        builder.HasIndex(m => m.StartsAt);
    }
}
