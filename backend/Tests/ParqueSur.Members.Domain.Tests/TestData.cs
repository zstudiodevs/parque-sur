using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Entities;
using ParqueSur.Shared.Enums;

namespace ParqueSur.Members.Domain.Tests;

/// <summary>Arrange común: fecha fija, afiliaciones en cada estado y categorías de Sports.</summary>
internal static class TestData
{
    public static readonly DateOnly Today = new(2026, 9, 27);

    /// <summary>Instante de las operaciones (lo pasan al dominio los repositorios con el reloj del club).</summary>
    public static readonly DateTime Now = new(2026, 9, 27, 15, 0, 0, DateTimeKind.Utc);

    public static readonly Guid AdminId = Guid.NewGuid();

    /// <summary>Nacimiento de alguien que hoy cumple exactamente <paramref name="years"/> años.</summary>
    public static DateOnly BornYearsAgo(int years) => Today.AddYears(-years);

    public static Membership Pending(PlanKind kind = PlanKind.Family, Guid? holderUserId = null)
    {
        var userId = holderUserId ?? Guid.NewGuid();
        return Membership.Request(Guid.NewGuid(), kind, userId, BornYearsAgo(40), userId, Today, Now);
    }

    public static Membership Active(PlanKind kind = PlanKind.Family) =>
        Membership.CreateApproved(Guid.NewGuid(), kind, Guid.NewGuid(), BornYearsAgo(40), AdminId, Today, Now);

    public static Membership InStatus(MembershipStatus status, PlanKind kind = PlanKind.Family)
    {
        switch (status)
        {
            case MembershipStatus.Pending:
                return Pending(kind);
            case MembershipStatus.Active:
                return Active(kind);
            case MembershipStatus.Suspended:
                var suspended = Active(kind);
                suspended.Suspend();
                return suspended;
            case MembershipStatus.Rejected:
                var rejected = Pending(kind);
                rejected.Reject(AdminId, "Sin datos", Now);
                return rejected;
            case MembershipStatus.Withdrawn:
                var withdrawn = Pending(kind);
                withdrawn.Withdraw(Now);
                return withdrawn;
            case MembershipStatus.Cancelled:
                var cancelled = Active(kind);
                cancelled.Cancel(Now);
                return cancelled;
            default:
                throw new ArgumentOutOfRangeException(nameof(status));
        }
    }

    /// <summary>Categoría disponible, mixta y sin límites de edad salvo que se indique otra cosa.</summary>
    public static EnrollmentCategoryDto Category(
        Guid? sportId = null, CategoryGender gender = CategoryGender.Mixed, int? minAge = null, int? maxAge = null, bool isAvailable = true) =>
        new(Guid.NewGuid(), sportId ?? Guid.NewGuid(), gender, minAge, maxAge, isAvailable);

    /// <summary>Inscribe a un miembro como lo haría un Admin (nace activa) o el socio (pendiente).</summary>
    public static SportEnrollment Enroll(
        Membership membership, Member member, EnrollmentCategoryDto? category = null, bool byAdmin = true, Gender gender = Gender.Female, int sportAge = 14) =>
        membership.Enroll(member, category ?? Category(), gender, sportAge, member.UserId ?? AdminId, byAdmin ? AdminId : null, Now);
}
