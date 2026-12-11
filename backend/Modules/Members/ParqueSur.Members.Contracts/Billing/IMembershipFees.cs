using ParqueSur.Members.Contracts.Enums;

namespace ParqueSur.Members.Contracts.Billing;

/// <summary>
/// Lo que paga cada afiliación por mes, para Billing: la cuota vigente del plan más el arancel vigente del deporte de
/// cada inscripción activa, sin lo bonificado (la misma regla que <c>MembershipDto.MonthlyTotal</c> y el ingreso
/// estimado del panel).
/// </summary>
public interface IMembershipFees
{
    /// <summary>El detalle de todas las afiliaciones activas, con las cuotas vigentes hoy.</summary>
    Task<IReadOnlyList<MembershipFeesDto>> GetActive(CancellationToken cancellationToken);

    /// <summary>El detalle de una afiliación (en cualquier estado), con las cuotas vigentes hoy.</summary>
    Task<MembershipFeesDto> Get(Guid membershipId, CancellationToken cancellationToken);

    /// <summary>La afiliación viva del usuario (o, si no tiene, la última en que fue titular); null si nunca tuvo.</summary>
    Task<UserMembershipDto?> GetMembershipOfUser(Guid userId, CancellationToken cancellationToken);
}

/// <param name="HolderName">"Juana Pérez", de Users.</param>
/// <param name="Lines">
/// Primero la cuota del plan y después un renglón por inscripción activa (sin los que no tienen monto). Lo bonificado
/// va en $0, con "(bonificada)" o "(bonificado)" en la descripción.
/// </param>
public record MembershipFeesDto(
    Guid MembershipId,
    MembershipStatus Status,
    Guid HolderUserId,
    string HolderName,
    IReadOnlyList<FeeLineDto> Lines,
    decimal Total);

/// <param name="Description">"Cuota social · Grupo familiar" o "Hockey sobre césped · Lucía Pérez".</param>
public record FeeLineDto(FeeLineKind Kind, string Description, decimal Amount);

public enum FeeLineKind
{
    Plan = 1,
    Sport = 2,
}

public record UserMembershipDto(Guid MembershipId, MembershipStatus Status, bool IsHolder);
