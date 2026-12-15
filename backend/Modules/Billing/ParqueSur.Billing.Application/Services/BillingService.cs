using Microsoft.Extensions.Logging;
using ParqueSur.Billing.Application.Exceptions;
using ParqueSur.Billing.Application.Extensions;
using ParqueSur.Billing.Application.Notifications;
using ParqueSur.Billing.Contracts;
using ParqueSur.Billing.Contracts.Dtos;
using ParqueSur.Billing.Contracts.Repositories;
using ParqueSur.Billing.Contracts.Services;
using ParqueSur.Members.Contracts.Billing;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Shared.Time;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Billing.Application.Services;

/// <summary>
/// Casos de uso de las cuotas y los pagos. Qué paga cada afiliación y quién es su titular lo sabe Members
/// (<see cref="IMembershipFees"/>); los nombres y emails de los titulares, Users.
/// </summary>
internal class BillingService(
    ILogger<BillingService> logger,
    IBillingRepository billingRepository,
    IMembershipFees membershipFees,
    IUserDirectory userDirectory,
    BillingNotifier notifier,
    ClubClock clock) : IBillingService
{
    private const int SearchUserLimit = 200;
    public const int MaxPageSize = 100;
    /// <summary>Tope de filas de una exportación a Excel.</summary>
    public const int MaxExportRows = 10_000;

    public Task<OperationResult<AccountDto>> GetMyAccountAsync(Guid userId, CancellationToken cancellationToken) =>
        Run(nameof(GetMyAccountAsync), userId, async () =>
        {
            var membership = await membershipFees.GetMembershipOfUser(userId, cancellationToken)
                ?? throw new BillingNoMembershipException(userId);
            if (!membership.IsHolder)
                throw new BillingNotHolderException(membership.MembershipId);
            return await Account(membership.MembershipId, cancellationToken);
        });

    public Task<OperationResult<AccountDto>> GetAccountAsync(Guid membershipId, CancellationToken cancellationToken) =>
        Run(nameof(GetAccountAsync), membershipId, () => Account(membershipId, cancellationToken));

    public Task<OperationResult<AccountDto>> CreateChargeAsync(
        Guid adminUserId, Guid membershipId, CreateChargeRequest request, CancellationToken cancellationToken) =>
        Run(nameof(CreateChargeAsync), membershipId, async () =>
        {
            if (!BillingMonth.TryParse(request.Month, out var month))
                throw new BillingMonthFormatException(request.Month);
            if (month > BillingMonth.Of(clock.Today))
                throw new ChargeMonthInFutureException(request.Month);

            var fees = await membershipFees.Get(membershipId, cancellationToken);
            if (fees.Status is not (MembershipStatus.Active or MembershipStatus.Suspended))
                throw new MembershipNotBillableException(fees.Status);

            await billingRepository.CreateCharge(month, ToNewCharge(fees), adminUserId, cancellationToken);
            return await Account(fees, cancellationToken);
        });

    public Task<OperationResult<AccountDto>> VoidChargeAsync(
        Guid adminUserId, Guid chargeId, VoidRequest request, CancellationToken cancellationToken) =>
        Run(nameof(VoidChargeAsync), chargeId, async () =>
            await Account(await billingRepository.VoidCharge(chargeId, request.Reason, adminUserId, cancellationToken), cancellationToken));

    public Task<OperationResult<AccountDto>> RegisterPaymentAsync(
        Guid adminUserId, Guid membershipId, RegisterPaymentRequest request, CancellationToken cancellationToken) =>
        Run(nameof(RegisterPaymentAsync), membershipId, async () =>
        {
            // Que la afiliación exista (404) antes de buscarle cuotas
            var fees = await membershipFees.Get(membershipId, cancellationToken);
            var paymentId = await billingRepository.RegisterPayment(membershipId, request, adminUserId, cancellationToken);
            var account = await Account(fees, cancellationToken);
            await notifier.PaymentRegisteredAsync(account, account.Payments.First(p => p.Id == paymentId), adminUserId);
            return account;
        });

    public Task<OperationResult<AccountDto>> VoidPaymentAsync(
        Guid adminUserId, Guid paymentId, VoidRequest request, CancellationToken cancellationToken) =>
        Run(nameof(VoidPaymentAsync), paymentId, async () =>
        {
            var membershipId = await billingRepository.VoidPayment(paymentId, request.Reason, adminUserId, cancellationToken);
            var account = await Account(membershipId, cancellationToken);
            await notifier.PaymentVoidedAsync(account, account.Payments.First(p => p.Id == paymentId), adminUserId);
            return account;
        });

    public Task<OperationResult<PagedResult<DebtorDto>>> SearchDebtorsAsync(
        string? search, int minOverdueCount, int page, int pageSize, CancellationToken cancellationToken) =>
        Run(nameof(SearchDebtorsAsync), null, () =>
            Debtors(search, minOverdueCount, Math.Max(1, page), Math.Clamp(pageSize, 1, MaxPageSize), cancellationToken));

    public Task<OperationResult<IReadOnlyList<DebtorDto>>> ExportDebtorsAsync(
        string? search, int minOverdueCount, CancellationToken cancellationToken) =>
        Run(nameof(ExportDebtorsAsync), null, async () =>
            (await Debtors(search, minOverdueCount, 1, MaxExportRows, cancellationToken)).Items);

    /// <summary>Los deudores de la página con los datos del titular (de Users).</summary>
    private async Task<PagedResult<DebtorDto>> Debtors(
        string? search, int minOverdueCount, int page, int pageSize, CancellationToken cancellationToken)
    {
        var userIds = string.IsNullOrWhiteSpace(search)
            ? null
            : await userDirectory.SearchIds(search.Trim(), SearchUserLimit, cancellationToken);
        var result = await billingRepository.SearchDebtors(minOverdueCount, userIds, page, pageSize, cancellationToken);

        var holders = (await userDirectory.GetByIds(result.Items.Select(d => d.HolderUserId), cancellationToken)).ToDictionary(u => u.Id);
        return new PagedResult<DebtorDto>(
            [.. result.Items.Select(d =>
            {
                var holder = holders.GetValueOrDefault(d.HolderUserId);
                return new DebtorDto(
                    d.MembershipId,
                    d.HolderUserId,
                    holder is null ? string.Empty : $"{holder.FirstName} {holder.LastName}",
                    holder?.FirstName ?? string.Empty,
                    holder?.Email ?? string.Empty,
                    holder?.PhoneNumber,
                    holder?.WhatsAppConsent ?? false,
                    d.OverdueCount,
                    d.OverdueAmount,
                    d.OldestDueDate,
                    d.PendingCharges);
            })],
            result.Total,
            result.Page,
            result.PageSize);
    }

    public Task<OperationResult<BillingStatsDto>> GetStatsAsync(CancellationToken cancellationToken) =>
        Run(nameof(GetStatsAsync), null, () => billingRepository.GetStats(cancellationToken));

    /// <summary>Las cuotas de las afiliaciones activas, como las genera el proceso mensual.</summary>
    internal static NewChargeDto ToNewCharge(MembershipFeesDto fees) =>
        new(fees.MembershipId, fees.HolderUserId, [.. fees.Lines.Select(l => new ChargeLineDto(
            l.Kind == FeeLineKind.Plan ? Contracts.Enums.ChargeLineKind.Plan : Contracts.Enums.ChargeLineKind.Sport,
            l.Description,
            l.Amount))]);

    // --- Ayudas ------------------------------------------------------------------------------------

    private async Task<AccountDto> Account(Guid membershipId, CancellationToken cancellationToken) =>
        await Account(await membershipFees.Get(membershipId, cancellationToken), cancellationToken);

    private async Task<AccountDto> Account(MembershipFeesDto fees, CancellationToken cancellationToken)
    {
        var data = await billingRepository.GetAccount(fees.MembershipId, cancellationToken);
        return new AccountDto(fees.MembershipId, fees.HolderUserId, fees.HolderName, data.Balance, data.OverdueAmount, data.Charges, data.Payments);
    }

    /// <summary>Ejecuta la operación y traduce las excepciones de dominio/persistencia a un resultado fallido.</summary>
    private async Task<OperationResult<T>> Run<T>(string operation, Guid? target, Func<Task<T>> action)
    {
        try
        {
            return OperationResult<T>.Success(await action());
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogBillingOperationFailed(operation, target, ex);
            return OperationResult<T>.Failure(ex);
        }
    }
}
