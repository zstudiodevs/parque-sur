using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Constants;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Shared.Enums;

namespace ParqueSur.Members.Domain.Entities;

/// <summary>
/// Inscripción de un socio a un deporte, en su categoría base (jugar en categorías superiores es reglamento de cada
/// competencia y no se modela). El deporte y la categoría viven en Sports: aquí solo sus Ids.
/// Se crea y modifica solo a través de <see cref="Membership"/>.
/// </summary>
internal class SportEnrollment
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid MemberId { get; private set; }
    public Guid SportId { get; private set; }
    public Guid CategoryId { get; private set; }
    public EnrollmentStatus Status { get; private set; } = EnrollmentStatus.Pending;
    public DateTime RequestedAt { get; private set; } = DateTime.UtcNow;
    public Guid RequestedByUserId { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public Guid? ReviewedByUserId { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTime? EndedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    public bool IsLiving => Status is EnrollmentStatus.Pending or EnrollmentStatus.Active;

    private SportEnrollment() { }

    /// <param name="approvedByUserId">Si se indica (alta de un Admin), nace activa.</param>
    internal static SportEnrollment Create(
        Guid memberId, EnrollmentCategoryDto category, Gender gender, int sportAge, Guid requestedByUserId, Guid? approvedByUserId)
    {
        EnsureFits(category, gender, sportAge);

        SportEnrollment enrollment = new()
        {
            MemberId = memberId,
            SportId = category.SportId,
            CategoryId = category.CategoryId,
            RequestedByUserId = requestedByUserId,
        };
        if (approvedByUserId is { } adminUserId)
            enrollment.Approve(adminUserId);
        return enrollment;
    }

    internal void Approve(Guid adminUserId)
    {
        EnsureStatus(EnrollmentStatus.Pending);
        Status = EnrollmentStatus.Active;
        ReviewedAt = DateTime.UtcNow;
        ReviewedByUserId = adminUserId;
        Touch();
    }

    internal void Reject(Guid adminUserId, string reason)
    {
        EnsureStatus(EnrollmentStatus.Pending);
        reason = reason?.Trim() ?? string.Empty;
        if (reason.Length == 0)
            throw new RejectionReasonNullOrEmptyException(reason);
        if (reason.Length > MembershipConstants.RejectionReasonMaxLength)
            throw new RejectionReasonMaxLengthException(reason);

        Status = EnrollmentStatus.Rejected;
        RejectionReason = reason;
        ReviewedAt = DateTime.UtcNow;
        ReviewedByUserId = adminUserId;
        Touch();
    }

    /// <summary>Baja del deporte (o retiro de la solicitud si estaba pendiente).</summary>
    internal void End()
    {
        if (!IsLiving)
            throw new EnrollmentInvalidStatusException(Status);

        Status = EnrollmentStatus.Ended;
        EndedAt = DateTime.UtcNow;
        Touch();
    }

    /// <summary>El socio dejó el grupo o terminó la afiliación: sus inscripciones vivas terminan con él.</summary>
    internal void EndWithMember()
    {
        if (IsLiving)
            End();
    }

    /// <summary>Pasa a otra categoría del mismo deporte (p. ej. por edad), conservando la inscripción.</summary>
    internal void ChangeCategory(EnrollmentCategoryDto category, Gender gender, int sportAge)
    {
        if (!IsLiving)
            throw new EnrollmentInvalidStatusException(Status);
        if (category.SportId != SportId)
            throw new CategorySportMismatchException(category.CategoryId);
        EnsureFits(category, gender, sportAge);

        CategoryId = category.CategoryId;
        Touch();
    }

    /// <summary>La categoría tiene que estar disponible y aceptar el género y la edad deportiva del socio.</summary>
    private static void EnsureFits(EnrollmentCategoryDto category, Gender gender, int sportAge)
    {
        if (!category.IsAvailable)
            throw new CategoryNotAvailableException(category.CategoryId);

        var genderFits = category.Gender switch
        {
            CategoryGender.Mixed => true,
            CategoryGender.Male => gender == Gender.Male,
            CategoryGender.Female => gender == Gender.Female,
            _ => false,
        };
        if (!genderFits)
            throw new CategoryGenderMismatchException(category.Gender);

        if ((category.MinAge is { } min && sportAge < min) || (category.MaxAge is { } max && sportAge > max))
            throw new CategoryAgeMismatchException(sportAge);
    }

    private void EnsureStatus(EnrollmentStatus expected)
    {
        if (Status != expected)
            throw new EnrollmentInvalidStatusException(Status);
    }

    private void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }
}
