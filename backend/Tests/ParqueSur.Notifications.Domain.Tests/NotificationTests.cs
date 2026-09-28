using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Notifications.Domain.Constants;
using ParqueSur.Notifications.Domain.Entities;
using ParqueSur.Notifications.Domain.Exceptions;

namespace ParqueSur.Notifications.Domain.Tests;

public class NotificationTests
{
    private static readonly DateTime Now = new(2026, 9, 27, 15, 0, 0, DateTimeKind.Utc);
    private static readonly Guid UserId = Guid.NewGuid();

    private static Notification Create(
        Guid? userId = null,
        NotificationType type = NotificationType.MembershipApproved,
        string title = "Tu afiliación fue aprobada",
        string body = "Ya eres socio de Parque Sur.",
        string? link = "/membership") =>
        Notification.Create(userId ?? UserId, type, title, body, link);

    [Fact]
    public void Create_SetsDataAndStartsUnread()
    {
        var notification = Create(title: " Título ", body: " Cuerpo ", link: " /membership ");

        Assert.Equal(
            (UserId, NotificationType.MembershipApproved, "Título", "Cuerpo", "/membership"),
            (notification.UserId, notification.Type, notification.Title, notification.Body, notification.Link));
        Assert.NotEqual(Guid.Empty, notification.Id);
        Assert.Null(notification.ReadAt);
        Assert.False(notification.IsRead);
    }

    [Fact]
    public void Create_EmptyUser_Throws() =>
        Assert.Throws<NotificationUserIdEmptyException>(() => Create(userId: Guid.Empty));

    [Fact]
    public void Create_InvalidType_Throws() =>
        Assert.Throws<NotificationTypeInvalidException>(() => Create(type: (NotificationType)99));

    // --- Título y cuerpo -----------------------------------------------------------------------------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_EmptyTitle_Throws(string? title) =>
        Assert.Throws<NotificationTitleNullOrEmptyException>(() => Create(title: title!));

    [Fact]
    public void Create_TitleAtMaxLength_IsValid() =>
        Assert.Equal(NotificationConstants.TitleMaxLength, Create(title: new string('a', NotificationConstants.TitleMaxLength)).Title.Length);

    [Fact]
    public void Create_TitleTooLong_Throws() =>
        Assert.Throws<NotificationTitleMaxLengthException>(() => Create(title: new string('a', NotificationConstants.TitleMaxLength + 1)));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_EmptyBody_Throws(string? body) =>
        Assert.Throws<NotificationBodyNullOrEmptyException>(() => Create(body: body!));

    [Fact]
    public void Create_BodyAtMaxLength_IsValid() =>
        Assert.Equal(NotificationConstants.BodyMaxLength, Create(body: new string('a', NotificationConstants.BodyMaxLength)).Body.Length);

    [Fact]
    public void Create_BodyTooLong_Throws() =>
        Assert.Throws<NotificationBodyMaxLengthException>(() => Create(body: new string('a', NotificationConstants.BodyMaxLength + 1)));

    // --- Enlace ------------------------------------------------------------------------------------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_BlankLink_IsNull(string? link) =>
        Assert.Null(Create(link: link).Link);

    [Theory]
    [InlineData("/")]
    [InlineData("/membership")]
    [InlineData("/admin/memberships/123?view=all")]
    public void Create_InternalPath_IsValid(string link) =>
        Assert.Equal(link, Create(link: link).Link);

    [Theory]
    [InlineData("membership")]
    [InlineData("https://otro-sitio.test")]
    [InlineData("//otro-sitio.test")]
    [InlineData("/\\otro-sitio.test")]
    [InlineData("javascript:alert(1)")]
    public void Create_NonInternalLink_Throws(string link) =>
        Assert.Throws<NotificationLinkInvalidException>(() => Create(link: link));

    [Fact]
    public void Create_LinkAtMaxLength_IsValid() =>
        Assert.Equal(NotificationConstants.LinkMaxLength, Create(link: "/" + new string('a', NotificationConstants.LinkMaxLength - 1)).Link!.Length);

    [Fact]
    public void Create_LinkTooLong_Throws() =>
        Assert.Throws<NotificationLinkMaxLengthException>(() => Create(link: "/" + new string('a', NotificationConstants.LinkMaxLength)));

    // --- Lectura -----------------------------------------------------------------------------------

    [Fact]
    public void MarkRead_SetsReadAt()
    {
        var notification = Create();

        notification.MarkRead(Now);

        Assert.Equal(Now, notification.ReadAt);
        Assert.True(notification.IsRead);
    }

    [Fact]
    public void MarkRead_Twice_KeepsFirstReadAt()
    {
        var notification = Create();
        notification.MarkRead(Now);

        notification.MarkRead(Now.AddHours(1));

        Assert.Equal(Now, notification.ReadAt);
    }

    [Fact]
    public void Limits_MatchThePublicContract()
    {
        // Los módulos que publican recortan con NotificationLimits: tienen que coincidir con lo que valida el dominio
        Assert.Equal(120, NotificationConstants.TitleMaxLength);
        Assert.Equal(500, NotificationConstants.BodyMaxLength);
        Assert.Equal(200, NotificationConstants.LinkMaxLength);
    }
}
