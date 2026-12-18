using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Constants;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Text;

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
    public DateTime RequestedAt { get; private set; }
    public Guid RequestedByUserId { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public Guid? ReviewedByUserId { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTime? EndedAt { get; private set; }
    /// <summary>Estado que tenía al suspenderse la afiliación (Pending o Active); null si no está suspendida.</summary>
    public EnrollmentStatus? SuspendedFromStatus { get; private set; }
    /// <summary>
    /// El club no cobra el arancel del deporte (la cuota social sí). Se conserva al cambiar de categoría y al suspender
    /// o reactivar la afiliación.
    /// </summary>
    public bool IsBonified { get; private set; }
    /// <summary>Cuándo se bonificó; null si no está bonificada.</summary>
    public DateTime? BonifiedAt { get; private set; }
    public Guid? BonifiedByUserId { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    /// <summary>Viva: reserva el deporte (no se puede pedir otra inscripción al mismo). Incluye las suspendidas.</summary>
    public bool IsLiving => Status is EnrollmentStatus.Pending or EnrollmentStatus.Active or EnrollmentStatus.Suspended;

    private SportEnrollment() { }

    /// <param name="approvedByUserId">Si se indica (alta de un Admin), nace activa.</param>
    internal static SportEnrollment Create(
        Guid memberId, EnrollmentCategoryDto category, Gender gender, int sportAge, Guid requestedByUserId, Guid? approvedByUserId,
        DateTime now)
    {
        EnsureFits(category, gender, sportAge);

        SportEnrollment enrollment = new()
        {
            MemberId = memberId,
            SportId = category.SportId,
            CategoryId = category.CategoryId,
            RequestedByUserId = requestedByUserId,
            RequestedAt = now,
        };
        if (approvedByUserId is { } adminUserId)
            enrollment.Approve(adminUserId, now);
        return enrollment;
    }

    internal void Approve(Guid adminUserId, DateTime now)
    {
        EnsureStatus(EnrollmentStatus.Pending);
        Status = EnrollmentStatus.Active;
        ReviewedAt = now;
        ReviewedByUserId = adminUserId;
    }

    internal void Reject(Guid adminUserId, string reason, DateTime now)
    {
        EnsureStatus(EnrollmentStatus.Pending);
        reason = TextRules.FreeText(reason);
        if (reason.Length == 0)
            throw new RejectionReasonNullOrEmptyException(reason);
        if (reason.Length > MembershipConstants.RejectionReasonMaxLength)
            throw new RejectionReasonMaxLengthException(reason);

        Status = EnrollmentStatus.Rejected;
        RejectionReason = reason;
        ReviewedAt = now;
        ReviewedByUserId = adminUserId;
    }

    /// <summary>Baja del deporte (o retiro de la solicitud si estaba pendiente).</summary>
    internal void End(DateTime now)
    {
        if (!IsLiving)
            throw new EnrollmentInvalidStatusException(Status);

        Status = EnrollmentStatus.Ended;
        SuspendedFromStatus = null;
        EndedAt = now;
    }

    /// <summary>La afiliación se suspendió: la inscripción pendiente o activa queda en pausa hasta que se reactive.</summary>
    internal void Suspend()
    {
        if (Status is not (EnrollmentStatus.Pending or EnrollmentStatus.Active))
            return;

        SuspendedFromStatus = Status;
        Status = EnrollmentStatus.Suspended;
    }

    /// <summary>La afiliación se reactivó: vuelve al estado que tenía al suspenderse.</summary>
    internal void Resume()
    {
        if (Status != EnrollmentStatus.Suspended)
            return;

        Status = SuspendedFromStatus ?? EnrollmentStatus.Pending;
        SuspendedFromStatus = null;
    }

    /// <summary>El socio dejó el grupo o terminó la afiliación: sus inscripciones vivas terminan con él.</summary>
    internal void EndWithMember(DateTime now)
    {
        if (IsLiving)
            End(now);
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
    }

    /// <summary>El arancel del deporte deja de cobrarse (desde la próxima cuota que se genere).</summary>
    internal void Bonify(Guid adminUserId, DateTime now)
    {
        if (!IsLiving)
            throw new EnrollmentInvalidStatusException(Status);
        if (IsBonified)
            throw new EnrollmentAlreadyBonifiedException(Id);

        IsBonified = true;
        BonifiedAt = now;
        BonifiedByUserId = adminUserId;
    }

    /// <summary>El arancel del deporte vuelve a cobrarse (desde la próxima cuota que se genere).</summary>
    internal void RemoveBonification()
    {
        if (!IsLiving)
            throw new EnrollmentInvalidStatusException(Status);
        if (!IsBonified)
            throw new EnrollmentNotBonifiedException(Id);

        IsBonified = false;
        BonifiedAt = null;
        BonifiedByUserId = null;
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
}
