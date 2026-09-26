using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParqueSur.Members.Domain.Constants;
using ParqueSur.Members.Domain.Entities;

namespace ParqueSur.Members.Persistence.Configurations;

internal class PlanFeeEntityTypeConfiguration : IEntityTypeConfiguration<PlanFee>
{
    public void Configure(EntityTypeBuilder<PlanFee> builder)
    {
        builder.ToTable("PlanFees");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Id)
            .ValueGeneratedNever();
        builder.Property(f => f.Amount)
            .IsRequired()
            .HasPrecision(PlanConstants.FeeAmountPrecision, PlanConstants.FeeAmountScale);
        builder.Property(f => f.ValidFrom)
            .IsRequired();
        builder.Property(f => f.CreatedAt)
            .IsRequired();

        builder.HasIndex(f => new { f.PlanId, f.ValidFrom })
            .IsUnique();
    }
}
