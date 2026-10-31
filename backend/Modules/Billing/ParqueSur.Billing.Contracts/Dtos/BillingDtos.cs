using ParqueSur.Billing.Contracts.Enums;

namespace ParqueSur.Billing.Contracts.Dtos;

/// <summary>
/// Estado de cuenta de una afiliación. <paramref name="Balance"/>: todo lo que falta pagar (incluida la cuota del mes que
/// todavía no venció); <paramref name="OverdueAmount"/>: la parte vencida (la deuda). Cuotas y pagos, más recientes primero.
/// </summary>
public record AccountDto(
    Guid MembershipId,
    Guid HolderUserId,
    string HolderName,
    decimal Balance,
    decimal OverdueAmount,
    IReadOnlyList<ChargeDto> Charges,
    IReadOnlyList<PaymentDto> Payments);

/// <summary>
/// La cuota de un mes (<paramref name="Month"/>: <c>yyyy-MM</c>) con su detalle tal como se generó (no cambia si después
/// cambian las cuotas o las inscripciones). <paramref name="IsOverdue"/>: venció y le falta pagar.
/// </summary>
public record ChargeDto(
    Guid Id,
    string Month,
    DateOnly DueDate,
    decimal Total,
    decimal PaidAmount,
    decimal Balance,
    ChargeStatus Status,
    bool IsOverdue,
    IReadOnlyList<ChargeLineDto> Lines,
    string? VoidReason);

public record ChargeLineDto(ChargeLineKind Kind, string Description, decimal Amount);

/// <param name="Allocations">A qué cuotas se aplicó (vacío si se anuló).</param>
public record PaymentDto(
    Guid Id,
    decimal Amount,
    DateOnly PaidOn,
    PaymentMethod Method,
    string? Note,
    PaymentStatus Status,
    string? VoidReason,
    DateTime RegisteredAt,
    IReadOnlyList<PaymentAllocationDto> Allocations);

public record PaymentAllocationDto(Guid ChargeId, string Month, decimal Amount);

/// <summary>Pago registrado por un Admin. Se aplica a las cuotas más viejas primero. <paramref name="PaidOn"/>: hoy si no se indica.</summary>
public record RegisterPaymentRequest(decimal Amount, PaymentMethod Method, DateOnly? PaidOn, string? Note);

/// <summary>Anular un pago o una cuota (queda el registro, con el motivo).</summary>
public record VoidRequest(string Reason);

/// <summary>Generar a mano la cuota de un mes (<c>yyyy-MM</c>) de una afiliación, con las cuotas vigentes hoy.</summary>
public record CreateChargeRequest(string Month);

/// <summary>
/// Una afiliación con cuotas vencidas sin pagar. Con el nombre y el teléfono del titular y todas sus cuotas con saldo
/// (<paramref name="PendingCharges"/>, también la que todavía no venció), el Admin le arma el recordatorio por WhatsApp.
/// </summary>
/// <param name="HolderWhatsAppConsent">El titular aceptó recibir avisos por WhatsApp.</param>
public record DebtorDto(
    Guid MembershipId,
    Guid HolderUserId,
    string HolderName,
    string HolderFirstName,
    string HolderEmail,
    string? HolderPhoneNumber,
    bool HolderWhatsAppConsent,
    int OverdueCount,
    decimal OverdueAmount,
    DateOnly OldestDueDate,
    IReadOnlyList<PendingChargeDto> PendingCharges);

/// <summary>Una cuota con saldo (<paramref name="Month"/>: <c>yyyy-MM</c>), la más vieja primero.</summary>
public record PendingChargeDto(string Month, DateOnly DueDate, decimal Balance, bool IsOverdue);

/// <summary>
/// El aviso de la cuota del mes para el titular: lo que falta pagar de esa cuota y las anteriores que siguen con saldo
/// (<paramref name="PreviousCharges"/>, la más vieja primero).
/// </summary>
public record DuesReminderDto(
    Guid ChargeId,
    Guid MembershipId,
    Guid HolderUserId,
    string Month,
    DateOnly DueDate,
    decimal Balance,
    IReadOnlyList<PendingChargeDto> PreviousCharges);

/// <summary>
/// Resumen del mes en curso (<paramref name="Month"/>: <c>yyyy-MM</c>; <paramref name="IsGenerated"/>: ya se generaron
/// sus cuotas): lo facturado (cuotas del mes sin anular), lo cobrado (pagos con fecha en el mes), lo que falta cobrar
/// del mes, la deuda vencida, y cuántas afiliaciones con cuota en el mes no deben nada vencido o sí.
/// </summary>
public record BillingStatsDto(
    string Month,
    bool IsGenerated,
    decimal Billed,
    decimal Collected,
    decimal PendingThisMonth,
    decimal OverdueAmount,
    int MembershipsUpToDate,
    int MembershipsWithDebt);

// --- Lo que maneja el repositorio --------------------------------------------------------------------

/// <summary>Una cuota a generar: el detalle de la cuota de la afiliación en ese momento.</summary>
public record NewChargeDto(Guid MembershipId, Guid HolderUserId, IReadOnlyList<ChargeLineDto> Lines);

public record AccountDataDto(
    Guid MembershipId,
    decimal Balance,
    decimal OverdueAmount,
    IReadOnlyList<ChargeDto> Charges,
    IReadOnlyList<PaymentDto> Payments);

/// <summary>Una afiliación con deuda; el nombre del titular lo completa el servicio desde Users.</summary>
public record DebtorDataDto(
    Guid MembershipId,
    Guid HolderUserId,
    int OverdueCount,
    decimal OverdueAmount,
    DateOnly OldestDueDate,
    IReadOnlyList<PendingChargeDto> PendingCharges);
