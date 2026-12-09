using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParqueSur.Schedule.Domain.Constants;
using ParqueSur.Schedule.Domain.Entities;

namespace ParqueSur.Schedule.Persistence.Configurations;

internal class SportEventEntityTypeConfiguration : IEntityTypeConfiguration<SportEvent>
{
    public void Configure(EntityTypeBuilder<SportEvent> builder)
    {
        builder.ToTable("SportEvents");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id)
            .ValueGeneratedNever();
        // El deporte vive en el schema Sports: solo el Id, sin FK entre schemas
        builder.Property(e => e.SportId)
            .IsRequired();
        builder.Property(e => e.Title)
            .IsRequired()
            .HasMaxLength(SportEventConstants.TitleMaxLength);
        builder.Property(e => e.Description)
            .IsRequired(false)
            .HasMaxLength(SportEventConstants.DescriptionMaxLength);
        builder.Property(e => e.StartsAt)
            .IsRequired()
            .HasConversion(UtcConverters.Required);
        builder.Property(e => e.EndsAt)
            .IsRequired(false)
            .HasConversion(UtcConverters.Optional);
        builder.Property(e => e.Location)
            .IsRequired(false)
            .HasMaxLength(SportEventConstants.LocationMaxLength);
        builder.Property(e => e.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(MatchConstants.EnumMaxLength);
        builder.Property(e => e.CancelledAt)
            .IsRequired(false)
            .HasConversion(UtcConverters.Optional);
        builder.Property(e => e.CreatedByUserId)
            .IsRequired();
        builder.Property(e => e.CreatedAt)
            .IsRequired()
            .HasConversion(UtcConverters.Required);
        builder.Property(e => e.UpdatedAt)
            .IsRequired()
            .HasConversion(UtcConverters.Required);

        builder.HasMany(e => e.Categories)
            .WithOne()
            .HasForeignKey(c => c.EventId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(e => e.Categories)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(e => e.Responses)
            .WithOne()
            .HasForeignKey(r => r.EventId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(e => e.Responses)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Eventos de un deporte por fecha (listado de la subcomisión y agenda)
        builder.HasIndex(e => new { e.SportId, e.StartsAt });
    }
}

internal class SportEventCategoryEntityTypeConfiguration : IEntityTypeConfiguration<SportEventCategory>
{
    public void Configure(EntityTypeBuilder<SportEventCategory> builder)
    {
        builder.ToTable("SportEventCategories");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id)
            .ValueGeneratedNever();
        // La categoría vive en el schema Sports: solo el Id
        builder.Property(c => c.CategoryId)
            .IsRequired();
        builder.HasIndex(c => new { c.EventId, c.CategoryId })
            .IsUnique();
        builder.HasIndex(c => c.CategoryId);
    }
}

internal class SportEventResponseEntityTypeConfiguration : IEntityTypeConfiguration<SportEventResponse>
{
    public void Configure(EntityTypeBuilder<SportEventResponse> builder)
    {
        builder.ToTable("SportEventResponses");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id)
            .ValueGeneratedNever();
        // El miembro vive en el schema Members: solo el Id
        builder.Property(r => r.MemberId)
            .IsRequired();
        builder.Property(r => r.Response)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(MatchConstants.EnumMaxLength);
        builder.Property(r => r.RespondedAt)
            .IsRequired()
            .HasConversion(UtcConverters.Required);
        builder.Property(r => r.RespondedByUserId)
            .IsRequired();
        builder.Property(r => r.UpdatedAt)
            .IsRequired()
            .HasConversion(UtcConverters.Required);

        // Una respuesta por socio y evento
        builder.HasIndex(r => new { r.EventId, r.MemberId })
            .IsUnique();
    }
}
