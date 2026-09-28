namespace ParqueSur.Notifications.Contracts.Publishing;

/// <summary>
/// Lo usan los demás módulos (desde Application) para avisar a los usuarios. Se llama después de que la operación se
/// guardó y nunca lanza: si falla guardar o enviar la notificación, se registra y la operación sigue siendo un éxito.
/// </summary>
public interface INotificationPublisher
{
    Task PublishAsync(IReadOnlyCollection<NewNotification> notifications, CancellationToken cancellationToken);
}
