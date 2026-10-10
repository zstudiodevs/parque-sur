using Microsoft.Extensions.Logging;
using ParqueSur.Notifications.Application.Extensions;
using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Email;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Notifications.Contracts.Repositories;
using ParqueSur.Shared.Infrastructure;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Notifications.Application.Publishing;

/// <summary>
/// Guarda las notificaciones, las envía en tiempo real y encola por email las que lo piden
/// (<see cref="NewNotification.SendEmail"/>). Se llama cuando la operación que las origina ya se guardó (en otro
/// DbContext, sin transacción común), así que nunca lanza: un fallo se registra y la operación sigue siendo un éxito.
/// Solo se propaga la cancelación.
/// </summary>
internal class NotificationPublisher(
    ILogger<NotificationPublisher> logger,
    INotificationsRepository notificationsRepository,
    INotificationPusher pusher,
    IUserDirectory userDirectory,
    IEmailSender emailSender,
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

        await EmailAsync([.. notifications.Where(n => n.SendEmail)], cancellationToken);
    }

    private async Task EmailAsync(IReadOnlyList<NewNotification> notifications, CancellationToken cancellationToken)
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
                await emailSender.SendAsync(
                    EmailTemplates.Build(
                        user.Email,
                        notification.Title,
                        [$"Hola, {user.FirstName}:", notification.Body],
                        notification.Link is null ? null : ("Ver en Parque Sur", appUrls.Link(notification.Link)),
                        EmailFooter),
                    cancellationToken);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogNotificationEmailsFailed(notifications.Count, ex);
        }
    }
}
