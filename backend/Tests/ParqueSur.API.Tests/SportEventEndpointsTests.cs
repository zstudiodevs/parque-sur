using System.Net;
using System.Net.Http.Json;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Contracts.Enums;
using ParqueSur.Shared.Pagination;

namespace ParqueSur.API.Tests;

/// <summary>Eventos del deporte de punta a punta: los crea la subcomisión y los jugadores contestan si van.</summary>
public class SportEventEndpointsTests(ApiFixture fixture) : ApiTest(fixture)
{
    [Fact]
    public async Task Committee_CreatesAnEvent_ThePlayerConfirms_AndTheCommitteeSeesIt()
    {
        var admin = await SignInAdmin();
        var plan = await CreatePlan(admin.Client);
        var (hockey, primera) = await CreateSport(admin.Client);
        var committee = await SignIn("comision@parquesur.test", "Carla");
        await ActiveMembership(admin.Client, committee, plan.Id);
        await Read<CommitteeAssignmentDto>(await admin.Client.PostAsJsonAsync(
            "/api/Committees", new AssignCommitteeRequest(committee.Email, hockey.Id, null), Json, Ct));
        var player = await SignIn("juana@parquesur.test", "Juana");
        var membership = await ActiveMembership(admin.Client, player, plan.Id);
        var memberId = membership.Members[0].Id;
        await Read<MembershipDto>(await admin.Client.PostAsJsonAsync(
            $"/api/Memberships/{membership.Id}/members/{memberId}/enrollments", new EnrollRequest(primera.Id), Json, Ct));
        var outsider = await SignIn("pedro@parquesur.test", "Pedro");

        var request = new CreateSportEventRequest(
            hockey.Id, null, "Torneo de verano", "Traer vianda", Fixture.Clock.UtcNow.AddDays(10), null, "Club Náutico");

        // Ni un socio cualquiera ni la jugadora gestionan eventos
        await Problem(await player.Client.PostAsJsonAsync("/api/SportEvents", request, Json, Ct), HttpStatusCode.Forbidden, "NotEventManager");

        var created = await Read<SportEventDto>(
            await committee.Client.PostAsJsonAsync("/api/SportEvents", request, Json, Ct), HttpStatusCode.Created);
        Assert.Equal(("Hockey", true, 1, 0, 1), (created.SportName, created.CanManage, created.InvitedCount, created.GoingCount, created.NotGoingCount));

        // A la jugadora le llega el aviso y lo ve en su agenda
        var notification = (await Read<PagedResult<NotificationDto>>(await player.Client.GetAsync("/api/Notifications", Ct))).Items[0];
        Assert.Equal((NotificationType.SportEventCreated, $"/events/{created.Id}"), (notification.Type, notification.Link));
        var agenda = Assert.Single(await Read<IReadOnlyList<SportEventDto>>(await player.Client.GetAsync("/api/SportEvents/me", Ct)));
        Assert.Equal((false, true), (agenda.CanManage, Assert.Single(agenda.Attendees).CanRespond));

        var responded = await Read<SportEventDto>(await player.Client.PostAsJsonAsync(
            $"/api/SportEvents/{created.Id}/responses/{memberId}", new RespondSportEventRequest(CallupResponse.Confirmed), Json, Ct));
        Assert.Equal((1, 0), (responded.GoingCount, responded.NotGoingCount));

        var bySport = Assert.Single(await Read<IReadOnlyList<SportEventDto>>(
            await committee.Client.GetAsync($"/api/SportEvents?sportId={hockey.Id}", Ct)));
        Assert.Equal(("Juana", CallupResponse.Confirmed), (Assert.Single(bySport.Attendees).FirstName, bySport.Attendees[0].Response));

        // Quien no está invitado no lo ve ni contesta por otros
        await Problem(await outsider.Client.GetAsync($"/api/SportEvents/{created.Id}", Ct), HttpStatusCode.Forbidden, "SportEventAccessDenied");
        await Problem(
            await outsider.Client.PostAsJsonAsync($"/api/SportEvents/{created.Id}/responses/{memberId}",
                new RespondSportEventRequest(CallupResponse.Declined), Json, Ct),
            HttpStatusCode.Forbidden, "CannotRespondSportEvent");

        // Se suspende: aviso a la jugadora y ya no se contesta
        var cancelled = await Read<SportEventDto>(await committee.Client.PostAsync($"/api/SportEvents/{created.Id}/cancel", null, Ct));
        Assert.Equal(SportEventStatus.Cancelled, cancelled.Status);
        Assert.Equal(NotificationType.SportEventCancelled,
            (await Read<PagedResult<NotificationDto>>(await player.Client.GetAsync("/api/Notifications", Ct))).Items[0].Type);
        await Problem(
            await player.Client.PostAsJsonAsync($"/api/SportEvents/{created.Id}/responses/{memberId}",
                new RespondSportEventRequest(CallupResponse.Declined), Json, Ct),
            HttpStatusCode.BadRequest, "SportEventCancelled");
    }

    [Fact]
    public async Task Secretary_CannotManageEvents_TheAdminCan()
    {
        var admin = await SignInAdmin();
        var (hockey, _) = await CreateSport(admin.Client);
        var secretary = await SignInSecretary();

        await Problem(await secretary.Client.GetAsync($"/api/SportEvents?sportId={hockey.Id}", Ct), HttpStatusCode.Forbidden, "NotEventManager");
        Assert.Empty(await Read<IReadOnlyList<SportEventDto>>(await admin.Client.GetAsync($"/api/SportEvents?sportId={hockey.Id}", Ct)));
    }

    [Fact]
    public async Task Create_CategoryOfAnotherSport_ReturnsValidation()
    {
        var admin = await SignInAdmin();
        var (hockey, _) = await CreateSport(admin.Client);
        var (_, football) = await CreateSport(admin.Client, "Fútbol");

        await Problem(
            await admin.Client.PostAsJsonAsync("/api/SportEvents", new CreateSportEventRequest(
                hockey.Id, [football.Id], "Torneo", null, Fixture.Clock.UtcNow.AddDays(3), null, null), Json, Ct),
            HttpStatusCode.BadRequest, "SportEventCategoryNotAvailable");
    }
}
