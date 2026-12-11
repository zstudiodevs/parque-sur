using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParqueSur.Members.Domain.Constants;
using ParqueSur.Members.Domain.Entities;
using ParqueSur.Shared.Infrastructure.Persistence;

namespace ParqueSur.Members.Persistence.Configurations;

internal class MembershipPlanEntityTypeConfiguration : IEntityTypeConfiguration<MembershipPlan>
{
    public void Configure(EntityTypeBuilder<MembershipPlan> builder)
    {
        builder.ToTable("Plans");
        builder.HasKey(p => p.Id);
        // Ids generados por el dominio: así EF marca como Added los aranceles nuevos del agregado
        builder.Property(p => p.Id)
            .ValueGeneratedNever();
        builder.Property(p => p.Name)
            .IsRequired()
            .IsCaseInsensitive();
        builder.Property(p => p.Kind)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);
        builder.Property(p => p.Description)
            .IsRequired(false)
            .HasMaxLength(PlanConstants.DescriptionMaxLength);
        builder.Property(p => p.IsPublic)
            .IsRequired();
        builder.Property(p => p.IsBonified)
            .IsRequired()
            .HasDefaultValue(false);
        builder.Property(p => p.IsActive)
            .IsRequired();
        builder.Property(p => p.CreatedAt)
            .IsRequired();
        builder.Property(p => p.UpdatedAt)
            .IsRequired();

        builder.HasIndex(p => p.Name)
            .IsUnique();

        builder.HasMany(p => p.Fees)
            .WithOne()
            .HasForeignKey(f => f.PlanId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Fees)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
