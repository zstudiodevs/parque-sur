using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParqueSur.Sports.Domain.Constants;
using ParqueSur.Shared.Infrastructure.Persistence;
using ParqueSur.Sports.Domain.Entities;

namespace ParqueSur.Sports.Persistence.Configurations;

internal class CategoryEntityTypeConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id)
            .ValueGeneratedNever();
        builder.Property(c => c.Name)
            .IsRequired()
            .IsCaseInsensitive();
        builder.Property(c => c.Gender)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);
        builder.Property(c => c.MinAge)
            .IsRequired(false);
        builder.Property(c => c.MaxAge)
            .IsRequired(false);
        builder.Property(c => c.IsActive)
            .IsRequired();
        builder.Property(c => c.CreatedAt)
            .IsRequired();
        builder.Property(c => c.UpdatedAt)
            .IsRequired();

        builder.HasIndex(c => new { c.SportId, c.Name, c.Gender })
            .IsUnique();
    }
}
