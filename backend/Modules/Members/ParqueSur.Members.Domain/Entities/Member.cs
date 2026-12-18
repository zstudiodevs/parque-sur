using ParqueSur.Members.Contracts;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Constants;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Text;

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
    public DateTime JoinedAt { get; private set; }
    /// <summary>Cuándo pasó a ser socio (se aprobó o nació aprobado); null si nunca lo fue.</summary>
    public DateTime? ApprovedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? RemovedAt { get; private set; }

    private readonly List<SportEnrollment> enrollments = [];
    public IReadOnlyCollection<SportEnrollment> Enrollments => enrollments;

    public bool HasAccount => UserId is not null;
    public bool IsLiving => Status is MemberStatus.Pending or MemberStatus.Active;

    private Member() { }

    internal static Member CreateWithAccount(Guid membershipId, Guid userId, bool isHolder, MemberStatus status, DateTime now) => new()
    {
        MembershipId = membershipId,
        UserId = userId,
        IsHolder = isHolder,
        Status = status,
        JoinedAt = now,
        ApprovedAt = status == MemberStatus.Active ? now : null,
    };

    internal static Member CreateMinor(
        Guid membershipId, string firstName, string lastName, DateOnly birthDate, Gender gender, MemberStatus status, DateOnly today, DateTime now)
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
            JoinedAt = now,
            ApprovedAt = status == MemberStatus.Active ? now : null,
        };
    }

    internal void Activate(DateTime now)
    {
        EnsureStatus(MemberStatus.Pending);
        Status = MemberStatus.Active;
        ApprovedAt = now;
    }

    internal void Reject()
    {
        EnsureStatus(MemberStatus.Pending);
        Status = MemberStatus.Rejected;
    }

    internal void Remove(DateTime now)
    {
        if (!IsLiving)
            throw new MemberInvalidStatusException(Status);

        Status = MemberStatus.Removed;
        RemovedAt = now;
        EndEnrollments(now);
    }

    /// <summary>La afiliación terminó (rechazada, retirada o cancelada): el miembro deja de estar vivo.</summary>
    internal void End(DateTime now)
    {
        if (!IsLiving)
            return;

        Status = MemberStatus.Ended;
        RemovedAt = now;
        EndEnrollments(now);
    }

    internal SportEnrollment? FindEnrollment(Guid enrollmentId) => enrollments.SingleOrDefault(e => e.Id == enrollmentId);

    /// <summary>Solo una inscripción viva por deporte. Las reglas de la categoría las valida la inscripción.</summary>
    internal SportEnrollment Enroll(
        EnrollmentCategoryDto category, Gender gender, int sportAge, Guid requestedByUserId, Guid? approvedByUserId, DateTime now)
    {
        if (Status != MemberStatus.Active)
            throw new MemberInvalidStatusException(Status);
        if (enrollments.Any(e => e.IsLiving && e.SportId == category.SportId))
            throw new EnrollmentAlreadyExistsException(category.SportId);

        var enrollment = SportEnrollment.Create(Id, category, gender, sportAge, requestedByUserId, approvedByUserId, now);
        enrollments.Add(enrollment);
        return enrollment;
    }

    private void EndEnrollments(DateTime now)
    {
        foreach (var enrollment in enrollments)
            enrollment.EndWithMember(now);
    }

    /// <summary>La afiliación se suspendió: sus inscripciones pendientes y activas quedan suspendidas.</summary>
    internal void SuspendEnrollments()
    {
        foreach (var enrollment in enrollments)
            enrollment.Suspend();
    }

    /// <summary>La afiliación se reactivó: cada inscripción suspendida vuelve a su estado anterior.</summary>
    internal void ResumeEnrollments()
    {
        foreach (var enrollment in enrollments)
            enrollment.Resume();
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

    /// <summary>Se guarda normalizado (<see cref="TextNormalizer.PersonName"/>), como los nombres de las cuentas.</summary>
    private static string ValidateFirstName(string firstName)
    {
        firstName = TextNormalizer.PersonName(firstName);
        if (firstName.Length == 0)
            throw new MinorFirstNameNullOrEmptyException(firstName);
        if (firstName.Length < MemberConstants.FirstNameMinLength)
            throw new MinorFirstNameMinLengthException(firstName);
        if (firstName.Length > MemberConstants.FirstNameMaxLength)
            throw new MinorFirstNameMaxLengthException(firstName);
        if (!TextRules.IsPersonName(firstName))
            throw new MinorFirstNameInvalidCharactersException(firstName);
        return firstName;
    }

    private static string ValidateLastName(string lastName)
    {
        lastName = TextNormalizer.PersonName(lastName);
        if (lastName.Length == 0)
            throw new MinorLastNameNullOrEmptyException(lastName);
        if (lastName.Length < MemberConstants.LastNameMinLength)
            throw new MinorLastNameMinLengthException(lastName);
        if (lastName.Length > MemberConstants.LastNameMaxLength)
            throw new MinorLastNameMaxLengthException(lastName);
        if (!TextRules.IsPersonName(lastName))
            throw new MinorLastNameInvalidCharactersException(lastName);
        return lastName;
    }
}
