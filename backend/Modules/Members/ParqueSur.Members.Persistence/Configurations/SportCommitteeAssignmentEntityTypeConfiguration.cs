using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParqueSur.Members.Domain.Entities;

namespace ParqueSur.Members.Persistence.Configurations;

internal class SportCommitteeAssignmentEntityTypeConfiguration : IEntityTypeConfiguration<SportCommitteeAssignment>
{
    public void Configure(EntityTypeBuilder<SportCommitteeAssignment> builder)
    {
        builder.ToTable("SportCommitteeAssignments");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id)
            .ValueGeneratedNever();
        // El deporte vive en el schema Sports: solo el Id, sin FK entre schemas
        builder.Property(c => c.SportId)
            .IsRequired();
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

        // Respaldo de "no sumar dos veces al mismo socio a la subcomisión" (las terminadas tienen To)
        builder.HasIndex(c => new { c.MemberId, c.SportId })
            .IsUnique()
            .HasFilter("\"To\" IS NULL");
        builder.HasIndex(c => c.SportId);
    }
}
