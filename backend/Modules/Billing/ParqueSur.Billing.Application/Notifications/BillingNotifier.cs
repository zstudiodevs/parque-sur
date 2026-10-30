using Microsoft.Extensions.Logging;
using ParqueSur.Billing.Application.Extensions;
using ParqueSur.Billing.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Shared.Time;

namespace ParqueSur.Billing.Application.Notifications;

/// <summary>
/// Avisos de las cuotas al titular de la afiliación (en español, como los ve el socio). Se publican cuando la operación
/// ya se guardó: no se avisa a quien hizo la acción y un fallo solo se registra.
/// </summary>
internal class BillingNotifier(ILogger<BillingNotifier> logger, INotificationPublisher publisher, ClubClock clock)
{
    /// <summary>Enlace al estado de cuenta.</summary>
    public const string AccountLink = "/membership";

    /// <summary>Un pago registrado: cuánto, a qué meses se aplicó y cuánto queda por pagar. También por email (es un comprobante).</summary>
    public async Task PaymentRegisteredAsync(AccountDto account, PaymentDto payment, Guid actorUserId)
    {
        try
        {
            if (account.HolderUserId == actorUserId || account.HolderUserId == Guid.Empty)
                return;

            var year = clock.Today.Year;
            var applied = string.Join(", ", payment.Allocations.Select(a => $"{BillingTexts.Month(a.Month, year)} {BillingTexts.Money(a.Amount)}"));
            var body = $"Se aplicó a: {applied}. "
                + (account.Balance == 0 ? "Estás al día." : $"Saldo pendiente: {BillingTexts.Money(account.Balance)}.");

            NewNotification notification = new(
                account.HolderUserId,
                NotificationType.PaymentRegistered,
                Trim($"Registramos tu pago de {BillingTexts.Money(payment.Amount)}", NotificationLimits.TitleMaxLength),
                Trim(body, NotificationLimits.BodyMaxLength),
                AccountLink,
                SendEmail: true);
            // La operación ya se guardó: aunque el cliente se desconecte, el aviso se guarda igual
            await publisher.PublishAsync([notification], CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogNotificationsFailed(nameof(PaymentRegisteredAsync), ex);
        }
    }

    /// <summary>
    /// Un pago anulado (p. ej. una transferencia rechazada): lo aplicado vuelve a deberse. También por email, porque deja
    /// sin efecto el comprobante que se mandó al registrarlo.
    /// </summary>
    public async Task PaymentVoidedAsync(AccountDto account, PaymentDto payment, Guid actorUserId)
    {
        try
        {
            if (account.HolderUserId == actorUserId || account.HolderUserId == Guid.Empty)
                return;

            var reason = string.IsNullOrWhiteSpace(payment.VoidReason) ? string.Empty : $"Motivo: {payment.VoidReason.Trim()}. ";
            var body = reason + (account.Balance == 0 ? "Estás al día." : $"Saldo pendiente: {BillingTexts.Money(account.Balance)}.");

            NewNotification notification = new(
                account.HolderUserId,
                NotificationType.PaymentVoided,
                Trim($"Anulamos tu pago de {BillingTexts.Money(payment.Amount)}", NotificationLimits.TitleMaxLength),
                Trim(body, NotificationLimits.BodyMaxLength),
                AccountLink,
                SendEmail: true);
            await publisher.PublishAsync([notification], CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogNotificationsFailed(nameof(PaymentVoidedAsync), ex);
        }
    }

    private static string Trim(string text, int maxLength) =>
        text.Length <= maxLength ? text : string.Concat(text.AsSpan(0, maxLength - 1), "…");
}
