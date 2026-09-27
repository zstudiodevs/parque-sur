using ParqueSur.Members.Contracts;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Constants;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Shared.Enums;

namespace ParqueSur.Members.Domain.Entities;

/// <summary>
/// Socio dentro de una afiliación. Con cuenta (<see cref="UserId"/>): sus datos personales viven en Users.
/// Sin cuenta (menor de 15): nombre, apellido, nacimiento y género se guardan aquí.
/// Se crea y modifica solo a través de <see cref="Membership"/>.
/// </summary>
internal class Member
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid MembershipId { get; private set; }
    public Guid? UserId { get; private set; }
    public bool IsHolder { get; private set; }
    public MemberStatus Status { get; private set; } = MemberStatus.Pending;
    /// <summary>Número de socio: se asigna al aprobar al miembro.</summary>
    public long? MemberNumber { get; private set; }
    public string? FirstName { get; private set; }
    public string? LastName { get; private set; }
    public DateOnly? BirthDate { get; private set; }
    public Gender? Gender { get; private set; }
    public DateTime JoinedAt { get; private set; } = DateTime.UtcNow;
    /// <summary>Cuándo pasó a ser socio (se aprobó o nació aprobado); null si nunca lo fue.</summary>
    public DateTime? ApprovedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? RemovedAt { get; private set; }

    private readonly List<SportEnrollment> enrollments = [];
    public IReadOnlyCollection<SportEnrollment> Enrollments => enrollments;

    public bool HasAccount => UserId is not null;
    public bool IsLiving => Status is MemberStatus.Pending or MemberStatus.Active;

    private Member() { }

    internal static Member CreateWithAccount(Guid membershipId, Guid userId, bool isHolder, MemberStatus status) => new()
    {
        MembershipId = membershipId,
        UserId = userId,
        IsHolder = isHolder,
        Status = status,
        ApprovedAt = status == MemberStatus.Active ? DateTime.UtcNow : null,
    };

    internal static Member CreateMinor(
        Guid membershipId, string firstName, string lastName, DateOnly birthDate, Gender gender, MemberStatus status, DateOnly today)
    {
        if (birthDate > today)
            throw new MinorBirthDateInFutureException(birthDate);
        if (Age.On(birthDate, today) >= MembershipConstants.DependentMaxAge)
            throw new DependentMaxAgeException(birthDate);
        if (!Enum.IsDefined(gender))
            throw new MinorGenderInvalidException(gender);

        return new Member
        {
            MembershipId = membershipId,
            FirstName = ValidateFirstName(firstName),
            LastName = ValidateLastName(lastName),
            BirthDate = birthDate,
            Gender = gender,
            Status = status,
            ApprovedAt = status == MemberStatus.Active ? DateTime.UtcNow : null,
        };
    }

    internal void Activate()
    {
        EnsureStatus(MemberStatus.Pending);
        Status = MemberStatus.Active;
        ApprovedAt = DateTime.UtcNow;
        Touch();
    }

    internal void Reject()
    {
        EnsureStatus(MemberStatus.Pending);
        Status = MemberStatus.Rejected;
        Touch();
    }

    internal void Remove()
    {
        if (!IsLiving)
            throw new MemberInvalidStatusException(Status);

        Status = MemberStatus.Removed;
        RemovedAt = DateTime.UtcNow;
        EndEnrollments();
        Touch();
    }

    /// <summary>La afiliación terminó (rechazada, retirada o cancelada): el miembro deja de estar vivo.</summary>
    internal void End()
    {
        if (!IsLiving)
            return;

        Status = MemberStatus.Ended;
        RemovedAt = DateTime.UtcNow;
        EndEnrollments();
        Touch();
    }

    internal SportEnrollment? FindEnrollment(Guid enrollmentId) => enrollments.SingleOrDefault(e => e.Id == enrollmentId);

    /// <summary>Solo una inscripción viva por deporte. Las reglas de la categoría las valida la inscripción.</summary>
    internal SportEnrollment Enroll(
        EnrollmentCategoryDto category, Gender gender, int sportAge, Guid requestedByUserId, Guid? approvedByUserId)
    {
        if (Status != MemberStatus.Active)
            throw new MemberInvalidStatusException(Status);
        if (enrollments.Any(e => e.IsLiving && e.SportId == category.SportId))
            throw new EnrollmentAlreadyExistsException(category.SportId);

        var enrollment = SportEnrollment.Create(Id, category, gender, sportAge, requestedByUserId, approvedByUserId);
        enrollments.Add(enrollment);
        Touch();
        return enrollment;
    }

    private void EndEnrollments()
    {
        foreach (var enrollment in enrollments)
            enrollment.EndWithMember();
    }

    internal void AssignNumber(long memberNumber)
    {
        MemberNumber ??= memberNumber;
    }

    private void EnsureStatus(MemberStatus expected)
    {
        if (Status != expected)
            throw new MemberInvalidStatusException(Status);
    }

    private static string ValidateFirstName(string firstName)
    {
        firstName = firstName?.Trim() ?? string.Empty;
        if (firstName.Length == 0)
            throw new MinorFirstNameNullOrEmptyException(firstName);
        if (firstName.Length < MemberConstants.FirstNameMinLength)
            throw new MinorFirstNameMinLengthException(firstName);
        if (firstName.Length > MemberConstants.FirstNameMaxLength)
            throw new MinorFirstNameMaxLengthException(firstName);
        return firstName;
    }

    private static string ValidateLastName(string lastName)
    {
        lastName = lastName?.Trim() ?? string.Empty;
        if (lastName.Length == 0)
            throw new MinorLastNameNullOrEmptyException(lastName);
        if (lastName.Length < MemberConstants.LastNameMinLength)
            throw new MinorLastNameMinLengthException(lastName);
        if (lastName.Length > MemberConstants.LastNameMaxLength)
            throw new MinorLastNameMaxLengthException(lastName);
        return lastName;
    }

    private void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }
}
