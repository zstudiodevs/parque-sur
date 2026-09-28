using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Notifications.Domain.Constants;
using ParqueSur.Notifications.Domain.Exceptions;

namespace ParqueSur.Notifications.Domain.Entities;

/// <summary>
/// Aviso para un usuario (de Users: aquí solo su Id), con el texto ya armado en español y, opcionalmente, una ruta
/// interna del frontend a la que lleva. Se crea sin leer; <see cref="ReadAt"/> es cuándo la leyó.
/// </summary>
internal class Notification
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public NotificationType Type { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public string? Link { get; private set; }
    public DateTime? ReadAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public bool IsRead => ReadAt is not null;

    private Notification() { }

    internal static Notification Create(Guid userId, NotificationType type, string title, string body, string? link)
    {
        if (userId == Guid.Empty)
            throw new NotificationUserIdEmptyException(userId);
        if (!Enum.IsDefined(type))
            throw new NotificationTypeInvalidException(type);

        return new Notification
        {
            UserId = userId,
            Type = type,
            Title = ValidateTitle(title),
            Body = ValidateBody(body),
            Link = ValidateLink(link),
        };
    }

    /// <summary>La marca como leída; si ya lo estaba, conserva cuándo se leyó.</summary>
    internal void MarkRead(DateTime now) => ReadAt ??= now;

    private static string ValidateTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new NotificationTitleNullOrEmptyException(title);
        title = title.Trim();
        if (title.Length > NotificationConstants.TitleMaxLength)
            throw new NotificationTitleMaxLengthException(title);
        return title;
    }

    private static string ValidateBody(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            throw new NotificationBodyNullOrEmptyException(body);
        body = body.Trim();
        if (body.Length > NotificationConstants.BodyMaxLength)
            throw new NotificationBodyMaxLengthException(body);
        return body;
    }

    private static string? ValidateLink(string? link)
    {
        if (string.IsNullOrWhiteSpace(link))
            return null;
        link = link.Trim();
        if (link.Length > NotificationConstants.LinkMaxLength)
            throw new NotificationLinkMaxLengthException(link);
        // Solo rutas internas: "/membership" sí; "https://…", "//otro-sitio" o "membership" no
        if (!link.StartsWith('/') || link.StartsWith("//", StringComparison.Ordinal) || link.Contains('\\'))
            throw new NotificationLinkInvalidException(link);
        return link;
    }
}
