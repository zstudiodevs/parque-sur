using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParqueSur.Users.Domain.Constants;
using ParqueSur.Users.Domain.Entities;

namespace ParqueSur.Users.Persistence.Configurations;

internal class RefreshTokenEntityTypeConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.TokenHash)
            .IsRequired()
            .IsFixedLength()
            .HasMaxLength(RefreshTokenConstants.TokenHashLength);
        builder.Property(t => t.CreatedAt)
            .IsRequired();
        builder.Property(t => t.ExpiresAt)
            .IsRequired();
        builder.Property(t => t.RevokedAt)
            .IsRequired(false);
        builder.Ignore(t => t.IsRevoked);
        builder.Ignore(t => t.IsActive);

        builder.HasIndex(t => t.TokenHash)
            .IsUnique();
        builder.HasIndex(t => t.UserId);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
