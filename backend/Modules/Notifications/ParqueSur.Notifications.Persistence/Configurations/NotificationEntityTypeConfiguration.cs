using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ParqueSur.Notifications.Domain.Constants;
using ParqueSur.Notifications.Domain.Entities;

namespace ParqueSur.Notifications.Persistence.Configurations;

internal class NotificationEntityTypeConfiguration : IEntityTypeConfiguration<Notification>
{
    // Los instantes se guardan en UTC; al leerlos se marcan como tales para que viajen con "Z" y el navegador calcule
    // bien el "hace 5 min"
    private static readonly ValueConverter<DateTime, DateTime> Utc =
        new(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
    private static readonly ValueConverter<DateTime?, DateTime?> NullableUtc =
        new(v => v, v => v == null ? v : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc));

    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id)
            .ValueGeneratedNever();
        // El usuario vive en el schema Users: solo el Id, sin FK entre schemas
        builder.Property(n => n.UserId)
            .IsRequired();
        builder.Property(n => n.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(NotificationConstants.TypeMaxLength);
        builder.Property(n => n.Title)
            .IsRequired()
            .HasMaxLength(NotificationConstants.TitleMaxLength);
        builder.Property(n => n.Body)
            .IsRequired()
            .HasMaxLength(NotificationConstants.BodyMaxLength);
        builder.Property(n => n.Link)
            .IsRequired(false)
            .HasMaxLength(NotificationConstants.LinkMaxLength);
        builder.Property(n => n.ReadAt)
            .IsRequired(false)
            .HasConversion(NullableUtc);
        builder.Property(n => n.CreatedAt)
            .IsRequired()
            .HasConversion(Utc);
        builder.Ignore(n => n.IsRead);

        // Listado del usuario (más recientes primero) y contador de no leídas
        builder.HasIndex(n => new { n.UserId, n.CreatedAt });
        builder.HasIndex(n => n.UserId)
            .HasFilter("\"ReadAt\" IS NULL")
            .HasDatabaseName("IX_Notifications_UserId_Unread");
    }
}
