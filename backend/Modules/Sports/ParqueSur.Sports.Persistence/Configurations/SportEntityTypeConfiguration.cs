using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParqueSur.Sports.Domain.Constants;
using ParqueSur.Shared.Infrastructure.Persistence;
using ParqueSur.Sports.Domain.Entities;

namespace ParqueSur.Sports.Persistence.Configurations;

internal class SportEntityTypeConfiguration : IEntityTypeConfiguration<Sport>
{
    public void Configure(EntityTypeBuilder<Sport> builder)
    {
        builder.ToTable("Sports");
        builder.HasKey(s => s.Id);
        // Ids generados por el dominio: así EF marca como Added las categorías/aranceles nuevos del agregado
        builder.Property(s => s.Id)
            .ValueGeneratedNever();
        builder.Property(s => s.Name)
            .IsRequired()
            .IsCaseInsensitive();
        builder.Property(s => s.IsActive)
            .IsRequired();
        builder.Property(s => s.CreatedAt)
            .IsRequired();
        builder.Property(s => s.UpdatedAt)
            .IsRequired();

        builder.HasIndex(s => s.Name)
            .IsUnique();

        builder.HasMany(s => s.Categories)
            .WithOne()
            .HasForeignKey(c => c.SportId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(s => s.Categories)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(s => s.Fees)
            .WithOne()
            .HasForeignKey(f => f.SportId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(s => s.Fees)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
