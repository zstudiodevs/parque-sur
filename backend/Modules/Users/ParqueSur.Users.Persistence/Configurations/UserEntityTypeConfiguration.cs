using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParqueSur.Users.Domain.Constants;
using ParqueSur.Users.Domain.Entities;

namespace ParqueSur.Users.Persistence.Configurations;

internal class UserEntityTypeConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.Property(u => u.FirstName)
            .IsRequired()
            .HasMaxLength(UserConstants.FirstNameMaxLength);
        builder.Property(u => u.LastName)
            .IsRequired()
            .HasMaxLength(UserConstants.LastNameMaxLength);
        builder.Property(u => u.Street)
            .IsRequired()
            .HasMaxLength(UserConstants.StreetMaxLength);
        // Opcional solo en la base: las cuentas anteriores a la dirección por partes no lo tienen
        builder.Property(u => u.StreetNumber)
            .HasMaxLength(UserConstants.StreetNumberMaxLength);
        builder.Property(u => u.Unit)
            .HasMaxLength(UserConstants.UnitMaxLength);
        builder.Ignore(u => u.FormattedAddress);
        builder.Property(u => u.City)
            .IsRequired()
            .HasMaxLength(UserConstants.CityMaxLength);
        builder.Property(u => u.Email)
            .IsRequired()
            .HasMaxLength(UserConstants.EmailMaxLength);
        builder.Property(u => u.PhoneNumber)
            .IsRequired()
            .HasMaxLength(UserConstants.PhoneNumberMaxLength);
        builder.Property(u => u.BirthDate)
            .IsRequired();
        builder.Property(u => u.Gender)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);
        builder.Property(u => u.CreatedAt)
            .IsRequired();
        builder.Property(u => u.UpdatedAt)
            .IsRequired();
        builder.Property(u => u.DeletedAt)
            .IsRequired(false);
        builder.Property(u => u.LastLoginAt)
            .IsRequired(false);
        builder.Property(u => u.WhatsAppConsentAt)
            .IsRequired(false);
        builder.Property(u => u.PrivacyPolicyAcceptedAt)
            .IsRequired(false);
        builder.Property(u => u.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);
    }
}
