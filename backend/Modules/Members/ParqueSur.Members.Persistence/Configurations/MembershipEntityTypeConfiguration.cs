using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParqueSur.Members.Domain.Constants;
using ParqueSur.Members.Domain.Entities;

namespace ParqueSur.Members.Persistence.Configurations;

internal class MembershipEntityTypeConfiguration : IEntityTypeConfiguration<Membership>
{
    public void Configure(EntityTypeBuilder<Membership> builder)
    {
        builder.ToTable("Memberships");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id)
            .ValueGeneratedNever();
        builder.Property(m => m.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);
        builder.Property(m => m.RequestedAt)
            .IsRequired();
        builder.Property(m => m.RequestedByUserId)
            .IsRequired();
        builder.Property(m => m.ReviewedAt)
            .IsRequired(false);
        builder.Property(m => m.ReviewedByUserId)
            .IsRequired(false);
        builder.Property(m => m.RejectionReason)
            .IsRequired(false)
            .HasMaxLength(MembershipConstants.RejectionReasonMaxLength);
        builder.Property(m => m.UpdatedAt)
            .IsRequired();
        builder.Property(m => m.EndedAt)
            .IsRequired(false);
        builder.Ignore(m => m.Holder);
        builder.Ignore(m => m.IsLiving);

        builder.HasIndex(m => m.Status);
        builder.HasIndex(m => m.RequestedAt);

        // El plan es otro agregado del mismo módulo: solo la FK, sin navegación
        builder.HasOne<MembershipPlan>()
            .WithMany()
            .HasForeignKey(m => m.PlanId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(m => m.Members)
            .WithOne()
            .HasForeignKey(m => m.MembershipId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(m => m.Members)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
