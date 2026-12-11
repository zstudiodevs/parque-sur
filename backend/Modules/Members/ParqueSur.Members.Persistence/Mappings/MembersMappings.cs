using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Domain.Entities;

namespace ParqueSur.Members.Persistence.Mappings;

internal static class MembersMappings
{
    public static PlanDto ToDto(this MembershipPlan plan, DateOnly today) => new(
        plan.Id,
        plan.Name,
        plan.Kind,
        plan.Description,
        plan.IsPublic,
        plan.IsBonified,
        plan.IsActive,
        plan.FeeAt(today)?.ToDto());

    public static PlanFeeDto ToDto(this PlanFee fee) => new(
        fee.Id,
        fee.Amount,
        fee.ValidFrom);

    /// <summary>
    /// Titular primero y el resto por fecha de alta. Los aranceles de los deportes (y por tanto el total) los completa
    /// el servicio desde Sports: aquí el total es solo la cuota social (0 si el plan es bonificado).
    /// </summary>
    public static MembershipDto ToDto(this Membership membership, MembershipPlan plan, DateOnly today)
    {
        var planFee = plan.FeeAt(today);
        return new MembershipDto(
            membership.Id,
            membership.Status,
            new MembershipPlanInfoDto(plan.Id, plan.Name, plan.Kind, plan.IsBonified),
            planFee?.ToDto(),
            membership.RequestedAt,
            membership.ReviewedAt,
            membership.RejectionReason,
            [.. membership.Members
                .OrderByDescending(m => m.IsHolder)
                .ThenBy(m => m.JoinedAt)
                .Select(m => m.ToDto())],
            [],
            plan.IsBonified ? 0 : planFee?.Amount ?? 0);
    }

    /// <summary>Los socios con cuenta salen sin datos personales: los completa el servicio desde Users.</summary>
    public static MemberDto ToDto(this Member member) => new(
        member.Id,
        member.UserId,
        member.MemberNumber,
        member.Status,
        member.IsHolder,
        member.FirstName ?? string.Empty,
        member.LastName ?? string.Empty,
        null,
        member.BirthDate ?? default,
        member.Gender ?? default,
        member.JoinedAt,
        [.. member.Enrollments
            .OrderByDescending(e => e.RequestedAt)
            .Select(e => e.ToDto())]);

    /// <summary>Nombres de deporte y categoría vacíos: los completa el servicio desde Sports.</summary>
    public static EnrollmentDto ToDto(this SportEnrollment enrollment) => new(
        enrollment.Id,
        enrollment.MemberId,
        enrollment.SportId,
        string.Empty,
        enrollment.CategoryId,
        string.Empty,
        default,
        enrollment.Status,
        enrollment.RequestedAt,
        enrollment.ReviewedAt,
        enrollment.RejectionReason,
        enrollment.EndedAt,
        enrollment.IsBonified);
}
