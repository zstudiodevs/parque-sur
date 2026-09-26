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
        plan.IsActive,
        plan.FeeAt(today)?.ToDto());

    public static PlanFeeDto ToDto(this PlanFee fee) => new(
        fee.Id,
        fee.Amount,
        fee.ValidFrom);

    /// <summary>Titular primero y el resto por fecha de alta.</summary>
    public static MembershipDto ToDto(this Membership membership, MembershipPlan plan, DateOnly today) => new(
        membership.Id,
        membership.Status,
        new MembershipPlanInfoDto(plan.Id, plan.Name, plan.Kind),
        plan.FeeAt(today)?.ToDto(),
        membership.RequestedAt,
        membership.ReviewedAt,
        membership.RejectionReason,
        [.. membership.Members
            .OrderByDescending(m => m.IsHolder)
            .ThenBy(m => m.JoinedAt)
            .Select(m => m.ToDto())]);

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
        member.JoinedAt);
}
