using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParqueSur.Schedule.Domain.Constants;
using ParqueSur.Schedule.Domain.Entities;

namespace ParqueSur.Schedule.Persistence.Configurations;

internal class MatchCallupEntityTypeConfiguration : IEntityTypeConfiguration<MatchCallup>
{
    public void Configure(EntityTypeBuilder<MatchCallup> builder)
    {
        builder.ToTable("MatchCallups");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id)
            .ValueGeneratedNever();
        // El miembro vive en el schema Members: solo el Id, sin FK entre schemas
        builder.Property(c => c.MemberId)
            .IsRequired();
        builder.Property(c => c.Response)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(MatchConstants.EnumMaxLength);
        builder.Property(c => c.RespondedAt)
            .IsRequired(false)
            .HasConversion(UtcConverters.Optional);
        builder.Property(c => c.RespondedByUserId)
            .IsRequired(false);
        builder.Property(c => c.Note)
            .IsRequired(false)
            .HasMaxLength(MatchConstants.CallupNoteMaxLength);
        builder.Property(c => c.UpdatedAt)
            .IsRequired()
            .HasConversion(UtcConverters.Required);

        // Un miembro, una vez por partido; y "¿dónde está citado?" para la agenda
        builder.HasIndex(c => new { c.MatchId, c.MemberId })
            .IsUnique();
        builder.HasIndex(c => c.MemberId);
    }
}
