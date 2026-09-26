using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParqueSur.Sports.Domain.Constants;
using ParqueSur.Sports.Domain.Entities;

namespace ParqueSur.Sports.Persistence.Configurations;

internal class SportFeeEntityTypeConfiguration : IEntityTypeConfiguration<SportFee>
{
    public void Configure(EntityTypeBuilder<SportFee> builder)
    {
        builder.ToTable("SportFees");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Id)
            .ValueGeneratedNever();
        builder.Property(f => f.Amount)
            .IsRequired()
            .HasPrecision(SportFeeConstants.AmountPrecision, SportFeeConstants.AmountScale);
        builder.Property(f => f.ValidFrom)
            .IsRequired();
        builder.Property(f => f.CreatedAt)
            .IsRequired();

        builder.HasIndex(f => new { f.SportId, f.ValidFrom })
            .IsUnique();
    }
}
