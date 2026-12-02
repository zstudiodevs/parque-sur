using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParqueSur.Members.Domain.Constants;
using ParqueSur.Members.Domain.Entities;

namespace ParqueSur.Members.Persistence.Configurations;

internal class MemberEntityTypeConfiguration : IEntityTypeConfiguration<Member>
{
    public void Configure(EntityTypeBuilder<Member> builder)
    {
        builder.ToTable("Members");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id)
            .ValueGeneratedNever();
        builder.Property(m => m.UserId)
            .IsRequired(false);
        builder.Property(m => m.IsHolder)
            .IsRequired();
        builder.Property(m => m.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);
        builder.Property(m => m.MemberNumber)
            .IsRequired(false);
        builder.Property(m => m.FirstName)
            .IsRequired(false)
            .HasMaxLength(MemberConstants.FirstNameMaxLength);
        builder.Property(m => m.LastName)
            .IsRequired(false)
            .HasMaxLength(MemberConstants.LastNameMaxLength);
        builder.Property(m => m.BirthDate)
            .IsRequired(false);
        builder.Property(m => m.Gender)
            .IsRequired(false)
            .HasConversion<string>()
            .HasMaxLength(20);
        builder.Property(m => m.JoinedAt)
            .IsRequired();
        builder.Property(m => m.UpdatedAt)
            .IsRequired();
        builder.Property(m => m.RemovedAt)
            .IsRequired(false);
        builder.Property(m => m.ApprovedAt)
            .IsRequired(false);
        builder.Ignore(m => m.HasAccount);
        builder.Ignore(m => m.IsLiving);

        // Respaldo de "un usuario solo puede estar en una afiliación viva": los miembros vivos son Pending/Active
        // (al terminar la afiliación pasan a Ended)
        builder.HasIndex(m => m.UserId)
            .IsUnique()
            .HasFilter("\"UserId\" IS NOT NULL AND \"Status\" IN ('Pending', 'Active')");
        builder.HasIndex(m => m.MemberNumber)
            .IsUnique()
            .HasFilter("\"MemberNumber\" IS NOT NULL");

        builder.HasMany(m => m.Enrollments)
            .WithOne()
            .HasForeignKey(e => e.MemberId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(m => m.Enrollments)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
