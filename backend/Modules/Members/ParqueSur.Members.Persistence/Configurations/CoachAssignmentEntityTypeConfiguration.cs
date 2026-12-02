using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParqueSur.Members.Domain.Entities;

namespace ParqueSur.Members.Persistence.Configurations;

internal class CoachAssignmentEntityTypeConfiguration : IEntityTypeConfiguration<CoachAssignment>
{
    public void Configure(EntityTypeBuilder<CoachAssignment> builder)
    {
        builder.ToTable("CoachAssignments");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id)
            .ValueGeneratedNever();
        // Deporte y categoría viven en el schema Sports: solo los Id, sin FK entre schemas
        builder.Property(c => c.SportId)
            .IsRequired();
        builder.Property(c => c.CategoryId)
            .IsRequired();
        builder.Property(c => c.Role)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);
        builder.Property(c => c.From)
            .IsRequired();
        builder.Property(c => c.To)
            .IsRequired(false);
        builder.Property(c => c.CreatedAt)
            .IsRequired();
        builder.Property(c => c.UpdatedAt)
            .IsRequired();

        builder.HasOne<Member>()
            .WithMany()
            .HasForeignKey(c => c.MemberId)
            .OnDelete(DeleteBehavior.Restrict);

        // Respaldo de "no asignar dos veces al mismo entrenador a la categoría" (las terminadas tienen To)
        builder.HasIndex(c => new { c.MemberId, c.CategoryId })
            .IsUnique()
            .HasFilter("\"To\" IS NULL");
        builder.HasIndex(c => new { c.SportId, c.CategoryId });
    }
}
