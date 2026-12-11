using ParqueSur.Members.Contracts.Billing;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Repositories;

namespace ParqueSur.Members.Application.Services;

/// <summary>
/// El detalle de la cuota mensual de las afiliaciones para Billing. Usa <see cref="MembershipEnricher"/>, que es quien
/// calcula <c>MonthlyTotal</c>: la regla es una sola.
/// </summary>
internal class MembershipFees(IMembershipsRepository membershipsRepository, MembershipEnricher enricher) : IMembershipFees
{
    public async Task<IReadOnlyList<MembershipFeesDto>> GetActive(CancellationToken cancellationToken)
    {
        var ids = await membershipsRepository.GetActiveMembershipIds(cancellationToken);
        var result = new List<MembershipFeesDto>(ids.Count);
        foreach (var id in ids)
            result.Add(await Get(id, cancellationToken));
        return result;
    }

    public async Task<MembershipFeesDto> Get(Guid membershipId, CancellationToken cancellationToken) =>
        ToFees(await enricher.Enrich(await membershipsRepository.GetMembership(membershipId, cancellationToken), cancellationToken));

    public async Task<UserMembershipDto?> GetMembershipOfUser(Guid userId, CancellationToken cancellationToken)
    {
        var membership = await membershipsRepository.GetCurrentMembershipOfUser(userId, cancellationToken);
        return membership is null
            ? null
            : new UserMembershipDto(membership.Id, membership.Status, membership.Members.Any(m => m.IsHolder && m.UserId == userId));
    }

    private static MembershipFeesDto ToFees(MembershipDto membership)
    {
        var holder = membership.Members.FirstOrDefault(m => m.IsHolder);
        var names = membership.Members.ToDictionary(m => m.Id, m => $"{m.FirstName} {m.LastName}".Trim());

        // Lo bonificado queda como renglón en $0: el socio ve el beneficio y el total es lo que se cobra
        List<FeeLineDto> lines = [];
        if (membership.CurrentFee is { } planFee)
            lines.Add(membership.Plan.IsBonified
                ? new FeeLineDto(FeeLineKind.Plan, $"Cuota social · {membership.Plan.Name} (bonificada)", 0)
                : new FeeLineDto(FeeLineKind.Plan, $"Cuota social · {membership.Plan.Name}", planFee.Amount));
        lines.AddRange(membership.SportFees
            .Where(f => f.Amount is not null)
            .Select(f =>
            {
                var description = names.TryGetValue(f.MemberId, out var name) && name.Length > 0 ? $"{f.SportName} · {name}" : f.SportName;
                return f.IsBonified
                    ? new FeeLineDto(FeeLineKind.Sport, $"{description} (bonificado)", 0)
                    : new FeeLineDto(FeeLineKind.Sport, description, f.Amount!.Value);
            }));

        return new MembershipFeesDto(
            membership.Id,
            membership.Status,
            holder?.UserId ?? Guid.Empty,
            holder is null ? string.Empty : names[holder.Id],
            lines,
            membership.MonthlyTotal);
    }
}
