using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParqueSur.Members.Domain.Constants;
using ParqueSur.Members.Domain.Entities;

namespace ParqueSur.Members.Persistence.Configurations;

internal class SportEnrollmentEntityTypeConfiguration : IEntityTypeConfiguration<SportEnrollment>
{
    public void Configure(EntityTypeBuilder<SportEnrollment> builder)
    {
        builder.ToTable("Enrollments");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id)
            .ValueGeneratedNever();
        // Deporte y categoría viven en el schema Sports: solo los Id, sin FK entre schemas
        builder.Property(e => e.SportId)
            .IsRequired();
        builder.Property(e => e.CategoryId)
            .IsRequired();
        builder.Property(e => e.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);
        builder.Property(e => e.RequestedAt)
            .IsRequired();
        builder.Property(e => e.RequestedByUserId)
            .IsRequired();
        builder.Property(e => e.ReviewedAt)
            .IsRequired(false);
        builder.Property(e => e.ReviewedByUserId)
            .IsRequired(false);
        builder.Property(e => e.RejectionReason)
            .IsRequired(false)
            .HasMaxLength(MembershipConstants.RejectionReasonMaxLength);
        builder.Property(e => e.EndedAt)
            .IsRequired(false);
        builder.Property(e => e.SuspendedFromStatus)
            .IsRequired(false)
            .HasConversion<string>()
            .HasMaxLength(20);
        builder.Property(e => e.IsBonified)
            .IsRequired()
            .HasDefaultValue(false);
        builder.Property(e => e.BonifiedAt)
            .IsRequired(false);
        builder.Property(e => e.BonifiedByUserId)
            .IsRequired(false);
        builder.Property(e => e.UpdatedAt)
            .IsRequired();
        builder.Ignore(e => e.IsLiving);

        // Respaldo de "una sola inscripción viva por socio y deporte" (las suspendidas siguen reservando el deporte)
        builder.HasIndex(e => new { e.MemberId, e.SportId })
            .IsUnique()
            .HasFilter("\"Status\" IN ('Pending', 'Active', 'Suspended')");
        builder.HasIndex(e => new { e.SportId, e.CategoryId });
        builder.HasIndex(e => e.Status);
    }
}
