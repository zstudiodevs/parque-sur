using ParqueSur.Members.Contracts;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Constants;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Shared.Enums;

namespace ParqueSur.Members.Domain.Entities;

/// <summary>
/// Afiliación: la unidad que se aprueba y se cobra (individual o grupo familiar). Agregado raíz de sus miembros.
/// Las reglas que dependen del plan reciben su <see cref="PlanKind"/>; las que dependen de la edad del titular,
/// su fecha de nacimiento (vive en Users).
/// </summary>
internal class Membership
{
    private readonly List<Member> members = [];

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PlanId { get; private set; }
    public MembershipStatus Status { get; private set; } = MembershipStatus.Pending;
    public DateTime RequestedAt { get; private set; } = DateTime.UtcNow;
    public Guid RequestedByUserId { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public Guid? ReviewedByUserId { get; private set; }
    public string? RejectionReason { get; private set; }
    /// <summary>Cuándo terminó (rechazada, retirada o cancelada); null mientras está viva.</summary>
    public DateTime? EndedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    public IReadOnlyCollection<Member> Members => members;
    public Member Holder => members.Single(m => m.IsHolder);
    public bool IsLiving => Status is MembershipStatus.Pending or MembershipStatus.Active or MembershipStatus.Suspended;

    private Membership() { }

    /// <summary>Solicitud del socio: queda pendiente de aprobación.</summary>
    public static Membership Request(
        Guid planId, PlanKind planKind, Guid holderUserId, DateOnly holderBirthDate, Guid requestedByUserId, DateOnly today)
    {
        EnsureHolderAllowed(planKind, holderBirthDate, today);

        Membership membership = new()
        {
            PlanId = planId,
            RequestedByUserId = requestedByUserId,
        };
        membership.members.Add(Member.CreateWithAccount(membership.Id, holderUserId, isHolder: true, MemberStatus.Pending));
        return membership;
    }

    /// <summary>Alta en ventanilla hecha por un Admin: nace aprobada.</summary>
    public static Membership CreateApproved(
        Guid planId, PlanKind planKind, Guid holderUserId, DateOnly holderBirthDate, Guid adminUserId, DateOnly today)
    {
        var membership = Request(planId, planKind, holderUserId, holderBirthDate, adminUserId, today);
        membership.Approve(adminUserId);
        return membership;
    }

    public void Approve(Guid adminUserId)
    {
        EnsureStatus(MembershipStatus.Pending);

        foreach (var member in members.Where(m => m.Status == MemberStatus.Pending))
            member.Activate();
        Status = MembershipStatus.Active;
        MarkReviewed(adminUserId);
    }

    public void Reject(Guid adminUserId, string reason)
    {
        EnsureStatus(MembershipStatus.Pending);
        reason = reason?.Trim() ?? string.Empty;
        if (reason.Length == 0)
            throw new RejectionReasonNullOrEmptyException(reason);
        if (reason.Length > MembershipConstants.RejectionReasonMaxLength)
            throw new RejectionReasonMaxLengthException(reason);

        foreach (var member in members.Where(m => m.Status == MemberStatus.Pending))
            member.Reject();
        Status = MembershipStatus.Rejected;
        RejectionReason = reason;
        EndedAt = DateTime.UtcNow;
        MarkReviewed(adminUserId);
    }

    /// <summary>El socio retira su solicitud antes de que se revise.</summary>
    public void Withdraw()
    {
        EnsureStatus(MembershipStatus.Pending);
        EndMembers();
        Status = MembershipStatus.Withdrawn;
        EndedAt = DateTime.UtcNow;
        Touch();
    }

    public void Suspend()
    {
        EnsureStatus(MembershipStatus.Active);
        Status = MembershipStatus.Suspended;
        Touch();
    }

    public void Reactivate()
    {
        EnsureStatus(MembershipStatus.Suspended);
        Status = MembershipStatus.Active;
        Touch();
    }

    public void Cancel()
    {
        EnsureStatus(MembershipStatus.Active, MembershipStatus.Suspended);
        EndMembers();
        Status = MembershipStatus.Cancelled;
        EndedAt = DateTime.UtcNow;
        Touch();
    }

    /// <summary>Cambio de plan (p. ej. al aprobar): el grupo actual debe cumplir las reglas del plan nuevo.</summary>
    public void ChangePlan(Guid planId, PlanKind planKind, DateOnly holderBirthDate, DateOnly today)
    {
        EnsureStatus(MembershipStatus.Pending, MembershipStatus.Active, MembershipStatus.Suspended);
        var livingMembers = members.Count(m => m.IsLiving);
        if (planKind == PlanKind.Individual && livingMembers > 1)
            throw new IndividualPlanMemberLimitException(livingMembers);
        EnsureHolderAllowed(planKind, holderBirthDate, today);

        PlanId = planId;
        Touch();
    }

    public Member? FindMember(Guid memberId) => members.SingleOrDefault(m => m.Id == memberId);

    /// <summary>
    /// Agrega un socio con cuenta. Si la afiliación ya está activa y lo agrega un Admin, entra aprobado; si no,
    /// queda pendiente (en una afiliación pendiente se aprueba junto con ella).
    /// </summary>
    public Member AddMemberWithAccount(Guid userId, PlanKind planKind, bool addedByAdmin)
    {
        EnsureCanAddMembers(planKind);
        if (members.Any(m => m.IsLiving && m.UserId == userId))
            throw new MemberAlreadyInMembershipException(userId);

        var member = Member.CreateWithAccount(Id, userId, isHolder: false, NewMemberStatus(addedByAdmin));
        members.Add(member);
        Touch();
        return member;
    }

    /// <summary>Agrega un menor sin cuenta (solo en planes familiares). Mismo criterio de aprobación que los socios con cuenta.</summary>
    public Member AddMinor(
        string firstName, string lastName, DateOnly birthDate, Gender gender, PlanKind planKind, bool addedByAdmin, DateOnly today)
    {
        if (planKind != PlanKind.Family)
            throw new MinorRequiresFamilyPlanException(planKind);
        EnsureCanAddMembers(planKind);

        var member = Member.CreateMinor(Id, firstName, lastName, birthDate, gender, NewMemberStatus(addedByAdmin), today);
        members.Add(member);
        Touch();
        return member;
    }

    /// <summary>Aprueba un miembro agregado a una afiliación ya activa (los de una pendiente se aprueban con ella).</summary>
    public void ApproveMember(Member member)
    {
        EnsureStatus(MembershipStatus.Active);
        member.Activate();
        Touch();
    }

    public void RejectMember(Member member)
    {
        EnsureStatus(MembershipStatus.Active);
        member.Reject();
        Touch();
    }

    public void RemoveMember(Member member)
    {
        EnsureStatus(MembershipStatus.Pending, MembershipStatus.Active, MembershipStatus.Suspended);
        if (member.IsHolder)
            throw new HolderCannotBeRemovedException(member.Id);

        member.Remove();
        Touch();
    }

    /// <summary>El miembro al que pertenece la inscripción, si es de esta afiliación.</summary>
    public (Member Member, SportEnrollment Enrollment)? FindEnrollment(Guid enrollmentId) =>
        members
            .Select(m => (Member: m, Enrollment: m.FindEnrollment(enrollmentId)))
            .Where(x => x.Enrollment is not null)
            .Select(x => ((Member, SportEnrollment)?)(x.Member, x.Enrollment!))
            .SingleOrDefault();

    /// <summary>
    /// Inscribe a un miembro activo de una afiliación activa. Si la pide el socio queda pendiente; si la da de alta un
    /// Admin (<paramref name="approvedByUserId"/>), nace activa. El género y la edad deportiva son los del miembro.
    /// </summary>
    public SportEnrollment Enroll(
        Member member, EnrollmentCategoryDto category, Gender gender, int sportAge, Guid requestedByUserId, Guid? approvedByUserId)
    {
        EnsureStatus(MembershipStatus.Active);
        var enrollment = member.Enroll(category, gender, sportAge, requestedByUserId, approvedByUserId);
        Touch();
        return enrollment;
    }

    public void ApproveEnrollment(SportEnrollment enrollment, Guid adminUserId)
    {
        EnsureStatus(MembershipStatus.Active);
        enrollment.Approve(adminUserId);
        Touch();
    }

    public void RejectEnrollment(SportEnrollment enrollment, Guid adminUserId, string reason)
    {
        EnsureStatus(MembershipStatus.Active);
        enrollment.Reject(adminUserId, reason);
        Touch();
    }

    /// <summary>Baja del deporte (o retiro de la solicitud pendiente).</summary>
    public void EndEnrollment(SportEnrollment enrollment)
    {
        EnsureStatus(MembershipStatus.Active, MembershipStatus.Suspended);
        enrollment.End();
        Touch();
    }

    public void ChangeEnrollmentCategory(SportEnrollment enrollment, EnrollmentCategoryDto category, Gender gender, int sportAge)
    {
        EnsureStatus(MembershipStatus.Active, MembershipStatus.Suspended);
        enrollment.ChangeCategory(category, gender, sportAge);
        Touch();
    }

    private MemberStatus NewMemberStatus(bool addedByAdmin) =>
        addedByAdmin && Status == MembershipStatus.Active ? MemberStatus.Active : MemberStatus.Pending;

    private void EnsureCanAddMembers(PlanKind planKind)
    {
        EnsureStatus(MembershipStatus.Pending, MembershipStatus.Active);
        if (planKind == PlanKind.Individual)
            throw new IndividualPlanMemberLimitException(members.Count(m => m.IsLiving) + 1);
    }

    private static void EnsureHolderAllowed(PlanKind planKind, DateOnly holderBirthDate, DateOnly today)
    {
        if (planKind == PlanKind.Family && Age.On(holderBirthDate, today) < MembershipConstants.FamilyHolderMinAge)
            throw new FamilyHolderMinAgeException(holderBirthDate);
    }

    private void EnsureStatus(params MembershipStatus[] allowed)
    {
        if (!allowed.Contains(Status))
            throw new MembershipInvalidStatusException(Status);
    }

    private void EndMembers()
    {
        foreach (var member in members)
            member.End();
    }

    private void MarkReviewed(Guid adminUserId)
    {
        ReviewedAt = DateTime.UtcNow;
        ReviewedByUserId = adminUserId;
        Touch();
    }

    private void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }
}
