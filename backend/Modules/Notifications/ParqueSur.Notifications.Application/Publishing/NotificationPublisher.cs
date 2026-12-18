using Microsoft.Extensions.Logging;
using ParqueSur.Notifications.Application.Extensions;
using ParqueSur.Notifications.Application.WhatsApp;
using ParqueSur.Notifications.Contracts.Channels;
using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Email;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Notifications.Contracts.Repositories;
using ParqueSur.Notifications.Contracts.WhatsApp;
using ParqueSur.Shared.Infrastructure;
using ParqueSur.Shared.Text;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Notifications.Application.Publishing;

/// <summary>
/// Guarda las notificaciones, las envía en tiempo real y encola por WhatsApp y por email las que lo piden
/// (<see cref="NewNotification.SendWhatsApp"/>, <see cref="NewNotification.SendEmail"/>), solo por los canales activos
/// (<see cref="NotificationChannels"/>): la app funciona siempre. Se llama cuando la operación que las origina ya se
/// guardó (en otro DbContext, sin transacción común), así que nunca lanza: un fallo se registra y la operación sigue
/// siendo un éxito. Solo se propaga la cancelación.
/// </summary>
internal class NotificationPublisher(
    ILogger<NotificationPublisher> logger,
    INotificationsRepository notificationsRepository,
    INotificationPusher pusher,
    IUserDirectory userDirectory,
    IEmailSender emailSender,
    WhatsAppQueue whatsAppQueue,
    NotificationChannels channels,
    AppUrls appUrls) : INotificationPublisher
{
    public const string EmailFooter = "Recibes este aviso porque eres socio del Club Parque Sur. Lo ves también en la app.";

    public async Task PublishAsync(IReadOnlyCollection<NewNotification> notifications, CancellationToken cancellationToken)
    {
        if (notifications.Count == 0)
            return;

        IReadOnlyList<NotificationDto> saved;
        try
        {
            saved = await notificationsRepository.Add(notifications, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogNotificationsNotSaved(notifications.Count, ex);
            return;
        }

        foreach (var (notification, dto) in notifications.Zip(saved))
        {
            try
            {
                await pusher.PushAsync(notification.UserId, dto, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Ya está guardada: el usuario la verá al consultar sus notificaciones
                logger.LogNotificationNotPushed(dto.Id, notification.UserId, ex);
            }
        }

        await SendOutsideTheAppAsync(
            [.. notifications.Where(n => (n.SendEmail && channels.Email) || (n.SendWhatsApp && channels.WhatsApp))],
            cancellationToken);
    }

    /// <summary>WhatsApp si se pidió y se puede (canal activo, teléfono y consentimiento); si no, email si se pidió.</summary>
    private async Task SendOutsideTheAppAsync(IReadOnlyList<NewNotification> notifications, CancellationToken cancellationToken)
    {
        if (notifications.Count == 0)
            return;

        try
        {
            var users = (await userDirectory.GetByIds(notifications.Select(n => n.UserId), cancellationToken)).ToDictionary(u => u.Id);
            foreach (var notification in notifications)
            {
                if (!users.TryGetValue(notification.UserId, out var user))
                    continue;

                var link = notification.Link is null ? null : appUrls.Link(notification.Link);
                if (notification.SendWhatsApp && channels.WhatsApp && user.WhatsAppConsent && !string.IsNullOrWhiteSpace(user.PhoneNumber))
                {
                    await whatsAppQueue.SendAsync(
                        new WhatsAppMessage(user.PhoneNumber, WhatsAppText(user.FirstName, notification, link)), cancellationToken);
                    continue;
                }

                if (notification.SendEmail && channels.Email)
                {
                    await emailSender.SendAsync(
                        EmailTemplates.Build(
                            user.Email,
                            notification.Title,
                            [EmailTemplates.Greeting(user.FirstName), notification.Body],
                            link is null ? null : ("Ver en Parque Sur", link),
                            EmailFooter),
                        cancellationToken);
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogNotificationEmailsFailed(notifications.Count, ex);
        }
    }

    /// <summary>"Hola, Juana." + el título en negrita (asteriscos de WhatsApp) + el texto + el enlace a la app.</summary>
    internal static string WhatsAppText(string firstName, NewNotification notification, string? link) =>
        string.Join("\n\n", new[]
        {
            TextRules.IsPersonName(firstName) ? $"Hola, {firstName}." : "Hola.",
            $"*{notification.Title}*",
            notification.Body,
            link is null ? null : $"Ver en Parque Sur: {link}",
        }.Where(part => part is not null));
}
