using ParqueSur.Members.Contracts;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Constants;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Text;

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
    public DateTime RequestedAt { get; private set; }
    public Guid RequestedByUserId { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public Guid? ReviewedByUserId { get; private set; }
    public string? RejectionReason { get; private set; }
    /// <summary>Cuándo terminó (rechazada, retirada o cancelada); null mientras está viva.</summary>
    public DateTime? EndedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public IReadOnlyCollection<Member> Members => members;
    public Member Holder => members.Single(m => m.IsHolder);
    public bool IsLiving => Status is MembershipStatus.Pending or MembershipStatus.Active or MembershipStatus.Suspended;

    private Membership() { }

    /// <summary>Solicitud del socio: queda pendiente de aprobación.</summary>
    public static Membership Request(
        Guid planId, PlanKind planKind, Guid holderUserId, DateOnly holderBirthDate, Guid requestedByUserId, DateOnly today, DateTime now)
    {
        EnsureHolderAllowed(planKind, holderBirthDate, today);

        Membership membership = new()
        {
            PlanId = planId,
            RequestedByUserId = requestedByUserId,
            RequestedAt = now,
        };
        membership.members.Add(Member.CreateWithAccount(membership.Id, holderUserId, isHolder: true, MemberStatus.Pending, now));
        return membership;
    }

    /// <summary>Alta en ventanilla hecha por un Admin: nace aprobada.</summary>
    public static Membership CreateApproved(
        Guid planId, PlanKind planKind, Guid holderUserId, DateOnly holderBirthDate, Guid adminUserId, DateOnly today, DateTime now)
    {
        var membership = Request(planId, planKind, holderUserId, holderBirthDate, adminUserId, today, now);
        membership.Approve(adminUserId, now);
        return membership;
    }

    public void Approve(Guid adminUserId, DateTime now)
    {
        EnsureStatus(MembershipStatus.Pending);

        foreach (var member in members.Where(m => m.Status == MemberStatus.Pending))
            member.Activate(now);
        Status = MembershipStatus.Active;
        MarkReviewed(adminUserId, now);
    }

    public void Reject(Guid adminUserId, string reason, DateTime now)
    {
        EnsureStatus(MembershipStatus.Pending);
        reason = TextRules.FreeText(reason);
        if (reason.Length == 0)
            throw new RejectionReasonNullOrEmptyException(reason);
        if (reason.Length > MembershipConstants.RejectionReasonMaxLength)
            throw new RejectionReasonMaxLengthException(reason);

        foreach (var member in members.Where(m => m.Status == MemberStatus.Pending))
            member.Reject();
        Status = MembershipStatus.Rejected;
        RejectionReason = reason;
        EndedAt = now;
        MarkReviewed(adminUserId, now);
    }

    /// <summary>El socio retira su solicitud antes de que se revise.</summary>
    public void Withdraw(DateTime now)
    {
        EnsureStatus(MembershipStatus.Pending);
        EndMembers(now);
        Status = MembershipStatus.Withdrawn;
        EndedAt = now;
    }

    /// <summary>Suspende la afiliación y, con ella, las inscripciones pendientes y activas de sus miembros.</summary>
    public void Suspend()
    {
        EnsureStatus(MembershipStatus.Active);
        foreach (var member in members.Where(m => m.IsLiving))
            member.SuspendEnrollments();
        Status = MembershipStatus.Suspended;
    }

    /// <summary>Reactiva la afiliación: cada inscripción suspendida vuelve al estado que tenía.</summary>
    public void Reactivate()
    {
        EnsureStatus(MembershipStatus.Suspended);
        foreach (var member in members.Where(m => m.IsLiving))
            member.ResumeEnrollments();
        Status = MembershipStatus.Active;
    }

    public void Cancel(DateTime now)
    {
        EnsureStatus(MembershipStatus.Active, MembershipStatus.Suspended);
        EndMembers(now);
        Status = MembershipStatus.Cancelled;
        EndedAt = now;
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
    }

    public Member? FindMember(Guid memberId) => members.SingleOrDefault(m => m.Id == memberId);

    /// <summary>
    /// Agrega un socio con cuenta. Si la afiliación ya está activa y lo agrega un Admin, entra aprobado; si no,
    /// queda pendiente (en una afiliación pendiente se aprueba junto con ella).
    /// </summary>
    public Member AddMemberWithAccount(Guid userId, PlanKind planKind, bool addedByAdmin, DateTime now)
    {
        EnsureCanAddMembers(planKind);
        if (members.Any(m => m.IsLiving && m.UserId == userId))
            throw new MemberAlreadyInMembershipException(userId);

        var member = Member.CreateWithAccount(Id, userId, isHolder: false, NewMemberStatus(addedByAdmin), now);
        members.Add(member);
        return member;
    }

    /// <summary>Agrega un menor sin cuenta (solo en planes familiares). Mismo criterio de aprobación que los socios con cuenta.</summary>
    public Member AddMinor(
        string firstName, string lastName, DateOnly birthDate, Gender gender, PlanKind planKind, bool addedByAdmin, DateOnly today, DateTime now)
    {
        if (planKind != PlanKind.Family)
            throw new MinorRequiresFamilyPlanException(planKind);
        EnsureCanAddMembers(planKind);

        var member = Member.CreateMinor(Id, firstName, lastName, birthDate, gender, NewMemberStatus(addedByAdmin), today, now);
        members.Add(member);
        return member;
    }

    /// <summary>Aprueba un miembro agregado a una afiliación ya activa (los de una pendiente se aprueban con ella).</summary>
    public void ApproveMember(Member member, DateTime now)
    {
        EnsureStatus(MembershipStatus.Active);
        member.Activate(now);
    }

    public void RejectMember(Member member)
    {
        EnsureStatus(MembershipStatus.Active);
        member.Reject();
    }

    public void RemoveMember(Member member, DateTime now)
    {
        EnsureStatus(MembershipStatus.Pending, MembershipStatus.Active, MembershipStatus.Suspended);
        if (member.IsHolder)
            throw new HolderCannotBeRemovedException(member.Id);

        member.Remove(now);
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
        Member member, EnrollmentCategoryDto category, Gender gender, int sportAge, Guid requestedByUserId, Guid? approvedByUserId, DateTime now)
    {
        EnsureStatus(MembershipStatus.Active);
        var enrollment = member.Enroll(category, gender, sportAge, requestedByUserId, approvedByUserId, now);
        return enrollment;
    }

    public void ApproveEnrollment(SportEnrollment enrollment, Guid adminUserId, DateTime now)
    {
        EnsureStatus(MembershipStatus.Active);
        enrollment.Approve(adminUserId, now);
    }

    public void RejectEnrollment(SportEnrollment enrollment, Guid adminUserId, string reason, DateTime now)
    {
        EnsureStatus(MembershipStatus.Active);
        enrollment.Reject(adminUserId, reason, now);
    }

    /// <summary>Baja del deporte (o retiro de la solicitud pendiente).</summary>
    public void EndEnrollment(SportEnrollment enrollment, DateTime now)
    {
        EnsureStatus(MembershipStatus.Active, MembershipStatus.Suspended);
        enrollment.End(now);
    }

    public void ChangeEnrollmentCategory(SportEnrollment enrollment, EnrollmentCategoryDto category, Gender gender, int sportAge)
    {
        EnsureStatus(MembershipStatus.Active, MembershipStatus.Suspended);
        enrollment.ChangeCategory(category, gender, sportAge);
    }

    /// <summary>El club deja de cobrar el arancel del deporte de esta inscripción.</summary>
    public void BonifyEnrollment(SportEnrollment enrollment, Guid adminUserId, DateTime now)
    {
        EnsureStatus(MembershipStatus.Active, MembershipStatus.Suspended);
        enrollment.Bonify(adminUserId, now);
    }

    public void RemoveEnrollmentBonification(SportEnrollment enrollment)
    {
        EnsureStatus(MembershipStatus.Active, MembershipStatus.Suspended);
        enrollment.RemoveBonification();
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

    private void EndMembers(DateTime now)
    {
        foreach (var member in members)
            member.End(now);
    }

    private void MarkReviewed(Guid adminUserId, DateTime now)
    {
        ReviewedAt = now;
        ReviewedByUserId = adminUserId;
    }
}
