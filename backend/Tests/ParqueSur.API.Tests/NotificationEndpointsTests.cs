using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.API.Realtime;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Channels;
using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Shared.Pagination;

namespace ParqueSur.API.Tests;

/// <summary>Notificaciones de punta a punta: las genera Members, se consultan por la API y llegan por el hub.</summary>
public class NotificationEndpointsTests(ApiFixture fixture) : ApiTest(fixture)
{
    private static readonly TimeSpan HubTimeout = TimeSpan.FromSeconds(10);

    private async Task<PagedResult<NotificationDto>> List(Session session, string query = "") =>
        await Read<PagedResult<NotificationDto>>(await session.Client.GetAsync($"/api/Notifications{query}", Ct));

    private async Task<int> UnreadCount(Session session) =>
        (await Read<UnreadCountDto>(await session.Client.GetAsync("/api/Notifications/unread-count", Ct))).Count;

    /// <summary>Solicitud de afiliación pendiente del socio.</summary>
    private static async Task<MembershipDto> RequestMembership(Session member, Guid planId) =>
        await Read<MembershipDto>(await member.Client.PostAsJsonAsync("/api/Memberships/me", new RequestMembershipRequest(planId), Json, Ct));

    [Fact]
    public async Task Channels_AreTheServerConfiguration()
    {
        var juana = await SignIn("juana@parquesur.test");

        // La fixture activa los dos (apagados es lo que trae la configuración por defecto)
        Assert.Equal(new NotificationChannels(Email: true, WhatsApp: true),
            await Read<NotificationChannels>(await juana.Client.GetAsync("/api/Notifications/channels", Ct)));
    }

    [Fact]
    public async Task ApproveMembership_NotifiesHolderOnly()
    {
        var admin = await SignInAdmin();
        var member = await SignIn("juana@parquesur.test");
        var plan = await CreatePlan(admin.Client);

        await ActiveMembership(admin.Client, member, plan.Id);

        var page = await List(member);
        var notification = Assert.Single(page.Items);
        Assert.Equal(
            (NotificationType.MembershipApproved, "Tu afiliación fue aprobada", "/membership?inscribir=true", (DateTime?)null),
            (notification.Type, notification.Title, notification.Link, notification.ReadAt));
        Assert.Equal(1, await UnreadCount(member));
        Assert.Empty((await List(admin)).Items);
    }

    [Fact]
    public async Task CreatedAt_TravelsAsUtc()
    {
        var admin = await SignInAdmin();
        var member = await SignIn("juana@parquesur.test");
        await ActiveMembership(admin.Client, member, (await CreatePlan(admin.Client)).Id);

        var json = await member.Client.GetStringAsync("/api/Notifications", Ct);

        // El navegador calcula "hace 5 min" con este instante: tiene que venir con zona
        Assert.Matches("\"createdAt\":\"[^\"]+Z\"", json);
    }

    [Fact]
    public async Task MarkRead_AndReadAll_UpdateCount()
    {
        var admin = await SignInAdmin();
        var member = await SignIn("juana@parquesur.test");
        var plan = await CreatePlan(admin.Client);
        var membership = await ActiveMembership(admin.Client, member, plan.Id);
        await AssertStatus(await admin.Client.PostAsync($"/api/Memberships/{membership.Id}/suspend", null, Ct), HttpStatusCode.OK);
        await AssertStatus(await admin.Client.PostAsync($"/api/Memberships/{membership.Id}/reactivate", null, Ct), HttpStatusCode.OK);
        var items = (await List(member)).Items;
        Assert.Equal(["Tu afiliación se reactivó", "Tu afiliación está suspendida", "Tu afiliación fue aprobada"], items.Select(n => n.Title));

        await AssertStatus(await member.Client.PostAsync($"/api/Notifications/{items[0].Id}/read", null, Ct), HttpStatusCode.NoContent);

        Assert.Equal(2, await UnreadCount(member));
        Assert.Equal(2, (await List(member, "?unreadOnly=true")).Total);

        await AssertStatus(await member.Client.PostAsync("/api/Notifications/read-all", null, Ct), HttpStatusCode.NoContent);

        Assert.Equal(0, await UnreadCount(member));
        Assert.All((await List(member)).Items, n => Assert.NotNull(n.ReadAt));
    }

    [Fact]
    public async Task MarkRead_AnotherUsersNotification_ReturnsNotFound()
    {
        var admin = await SignInAdmin();
        var member = await SignIn("juana@parquesur.test");
        var other = await SignIn("pedro@parquesur.test", "Pedro");
        await ActiveMembership(admin.Client, member, (await CreatePlan(admin.Client)).Id);
        var notification = Assert.Single((await List(member)).Items);

        await Problem(
            await other.Client.PostAsync($"/api/Notifications/{notification.Id}/read", null, Ct),
            HttpStatusCode.NotFound,
            "NotificationNotFound");
        Assert.Equal(1, await UnreadCount(member));
    }

    // --- Tiempo real -------------------------------------------------------------------------------

    private HubConnection Hub(Session session, HttpTransportType transport)
    {
        var server = Fixture.Factory.Server;
        return new HubConnectionBuilder()
            .WithUrl(new Uri(server.BaseAddress, NotificationsHub.Path.TrimStart('/')), options =>
            {
                options.Transports = transport;
                options.AccessTokenProvider = () => Task.FromResult<string?>(session.Tokens.AccessToken);
                options.HttpMessageHandlerFactory = _ => server.CreateHandler();
                // Como el cliente de JavaScript en el navegador (que no puede mandar headers en un WebSocket): el token
                // viaja en el query string (access_token)
                options.WebSocketFactory = async (context, cancellationToken) =>
                {
                    var uri = new UriBuilder(context.Uri);
                    uri.Query = $"{uri.Query.TrimStart('?')}&access_token={Uri.EscapeDataString(session.Tokens.AccessToken)}";
                    return await server.CreateWebSocketClient().ConnectAsync(uri.Uri, cancellationToken);
                };
            })
            .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .Build();
    }

    [Theory]
    [InlineData(HttpTransportType.WebSockets)]
    [InlineData(HttpTransportType.LongPolling)]
    public async Task Hub_ReceivesNotificationForItsUser(HttpTransportType transport)
    {
        var admin = await SignInAdmin();
        var member = await SignIn("juana@parquesur.test");
        var other = await SignIn("pedro@parquesur.test", "Pedro");
        var plan = await CreatePlan(admin.Client);
        var requested = await RequestMembership(member, plan.Id);

        await using var memberHub = Hub(member, transport);
        await using var otherHub = Hub(other, transport);
        var received = new TaskCompletionSource<NotificationDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        var otherReceived = false;
        memberHub.On<NotificationDto>(NotificationsHub.NotificationCreated, n => received.TrySetResult(n));
        otherHub.On<NotificationDto>(NotificationsHub.NotificationCreated, _ => otherReceived = true);
        await memberHub.StartAsync(Ct);
        await otherHub.StartAsync(Ct);

        await AssertStatus(
            await admin.Client.PostAsJsonAsync($"/api/Memberships/{requested.Id}/reject", new RejectMembershipRequest("Falta el apto médico"), Json, Ct),
            HttpStatusCode.OK);

        var notification = await received.Task.WaitAsync(HubTimeout, Ct);
        Assert.Equal(
            (NotificationType.MembershipRejected, "Motivo: Falta el apto médico"),
            (notification.Type, notification.Body));
        Assert.Equal(notification.Id, Assert.Single((await List(member)).Items).Id);
        Assert.False(otherReceived);
    }

    [Fact]
    public async Task Hub_WithoutToken_IsRejected()
    {
        var server = Fixture.Factory.Server;
        await using var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(server.BaseAddress, NotificationsHub.Path.TrimStart('/')), options =>
            {
                options.Transports = HttpTransportType.LongPolling;
                options.HttpMessageHandlerFactory = _ => server.CreateHandler();
            })
            .Build();

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => connection.StartAsync(Ct));
        Assert.Equal(HttpStatusCode.Unauthorized, error.StatusCode);
    }

    [Fact]
    public async Task TokenInQueryString_IsOnlyAcceptedByTheHubs()
    {
        var member = await SignIn("juana@parquesur.test");

        var response = await Anonymous().GetAsync($"/api/Notifications?access_token={Uri.EscapeDataString(member.Tokens.AccessToken)}", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PusherIsTheSignalROne() =>
        Assert.IsType<SignalRNotificationPusher>(
            Fixture.Factory.Services.GetRequiredService<Notifications.Contracts.Publishing.INotificationPusher>());
}
