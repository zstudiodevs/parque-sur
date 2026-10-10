using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParqueSur.Users.Domain.Constants;
using ParqueSur.Users.Domain.Entities;

namespace ParqueSur.Users.Persistence.Configurations;

internal class PasswordResetTokenEntityTypeConfiguration : IEntityTypeConfiguration<PasswordResetToken>
{
    public void Configure(EntityTypeBuilder<PasswordResetToken> builder)
    {
        builder.ToTable("PasswordResetTokens");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.TokenHash)
            .IsRequired()
            .IsFixedLength()
            .HasMaxLength(PasswordResetConstants.TokenHashLength);
        builder.Property(t => t.CreatedAt)
            .IsRequired();
        builder.Property(t => t.ExpiresAt)
            .IsRequired();
        builder.Property(t => t.UsedAt)
            .IsRequired(false);
        builder.Ignore(t => t.IsUsed);

        builder.HasIndex(t => t.TokenHash)
            .IsUnique();
        builder.HasIndex(t => t.UserId);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
