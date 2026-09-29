using System.Net;
using System.Net.Http.Json;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Contracts.Enums;
using ParqueSur.Shared.Pagination;

namespace ParqueSur.API.Tests;

/// <summary>Partidos con citación de punta a punta: Schedule con Members, Users, Sports y Notifications reales.</summary>
public class MatchEndpointsTests(ApiFixture fixture) : ApiTest(fixture)
{
    private sealed record Team(Session Admin, Session Coach, Session Player, Guid CategoryId, Guid PlayerMemberId);

    /// <summary>Hockey Primera con una entrenadora (Carla) y una jugadora activa (Juana).</summary>
    private async Task<Team> CreateTeam()
    {
        var admin = await SignInAdmin();
        var plan = await CreatePlan(admin.Client);
        var (_, category) = await CreateSport(admin.Client);
        var coach = await SignIn("coach@parquesur.test", "Carla");
        await ActiveMembership(admin.Client, coach, plan.Id);
        var player = await SignIn("juana@parquesur.test", "Juana");
        var membership = await ActiveMembership(admin.Client, player, plan.Id);
        var memberId = membership.Members[0].Id;
        await Read<MembershipDto>(await admin.Client.PostAsJsonAsync(
            $"/api/Memberships/{membership.Id}/members/{memberId}/enrollments", new EnrollRequest(category.Id), Json, Ct));
        await Read<CoachAssignmentDto>(await admin.Client.PostAsJsonAsync(
            "/api/Coaches", new AssignCoachRequest(coach.Email, category.Id, CoachRole.HeadCoach, null), Json, Ct));
        return new Team(admin, coach, player, category.Id, memberId);
    }

    private CreateMatchRequest NewMatch(Team team, params Guid[] called) =>
        new(team.CategoryId, Fixture.Clock.UtcNow.AddDays(6), null, "Club Atlético", true, "Cancha 1", "Llegar con tiempo", called);

    [Fact]
    public async Task Callup_ReachesThePlayer_WhoConfirms_AndTheCoachSeesIt()
    {
        var team = await CreateTeam();

        var match = await Read<MatchDto>(
            await team.Coach.Client.PostAsJsonAsync("/api/Matches", NewMatch(team, team.PlayerMemberId), Json, Ct), HttpStatusCode.Created);

        Assert.Equal(("Primera", true, 1), (match.CategoryName, match.CanManage, match.PendingCount));
        // La jugadora recibe el aviso y ve el partido en su agenda
        // La más reciente (antes llegaron la aprobación de la afiliación y la inscripción)
        var notification = (await Read<PagedResult<NotificationDto>>(await team.Player.Client.GetAsync("/api/Notifications", Ct))).Items[0];
        Assert.Equal((NotificationType.MatchCallup, $"/matches/{match.Id}"), (notification.Type, notification.Link));
        var agenda = await Read<IReadOnlyList<MatchDto>>(await team.Player.Client.GetAsync("/api/Matches/me", Ct));
        var mine = Assert.Single(agenda);
        Assert.Equal((false, true), (mine.CanManage, Assert.Single(mine.Callups).CanRespond));

        var responded = await Read<MatchDto>(await team.Player.Client.PostAsJsonAsync(
            $"/api/Matches/{match.Id}/callups/{team.PlayerMemberId}/response", new RespondCallupRequest(CallupResponse.Confirmed, null), Json, Ct));
        Assert.Equal(1, responded.ConfirmedCount);

        var fromCoach = await Read<IReadOnlyList<MatchDto>>(await team.Coach.Client.GetAsync($"/api/Matches?categoryId={team.CategoryId}", Ct));
        Assert.Equal(CallupResponse.Confirmed, Assert.Single(Assert.Single(fromCoach).Callups).Response);
    }

    [Fact]
    public async Task OnlyTheCoachManages_AndOnlyTheCalledSeeTheMatch()
    {
        var team = await CreateTeam();
        var outsider = await SignIn("pedro@parquesur.test", "Pedro");

        // La jugadora no puede crear partidos de su categoría
        await Problem(await team.Player.Client.PostAsJsonAsync("/api/Matches", NewMatch(team), Json, Ct), HttpStatusCode.Forbidden, "NotMatchManager");

        var match = await Read<MatchDto>(
            await team.Coach.Client.PostAsJsonAsync("/api/Matches", NewMatch(team), Json, Ct), HttpStatusCode.Created);
        await Problem(await outsider.Client.GetAsync($"/api/Matches/{match.Id}", Ct), HttpStatusCode.Forbidden, "MatchAccessDenied");
        // El Admin sí lo ve y lo gestiona
        Assert.True((await Read<MatchDto>(await team.Admin.Client.GetAsync($"/api/Matches/{match.Id}", Ct))).CanManage);
    }

    [Fact]
    public async Task Cancel_NotifiesTheCalledAndClosesResponses()
    {
        var team = await CreateTeam();
        var match = await Read<MatchDto>(
            await team.Coach.Client.PostAsJsonAsync("/api/Matches", NewMatch(team, team.PlayerMemberId), Json, Ct), HttpStatusCode.Created);

        var cancelled = await Read<MatchDto>(await team.Coach.Client.PostAsync($"/api/Matches/{match.Id}/cancel", null, Ct));

        Assert.Equal(MatchStatus.Cancelled, cancelled.Status);
        var notifications = (await Read<PagedResult<NotificationDto>>(await team.Player.Client.GetAsync("/api/Notifications", Ct))).Items;
        Assert.Equal(NotificationType.MatchCancelled, notifications[0].Type);
        await Problem(
            await team.Player.Client.PostAsJsonAsync(
                $"/api/Matches/{match.Id}/callups/{team.PlayerMemberId}/response", new RespondCallupRequest(CallupResponse.Confirmed, null), Json, Ct),
            HttpStatusCode.BadRequest,
            "MatchCancelled");
    }

    [Fact]
    public async Task Create_InThePast_ReturnsBadRequest()
    {
        var team = await CreateTeam();

        await Problem(
            await team.Coach.Client.PostAsJsonAsync("/api/Matches", NewMatch(team) with { StartsAt = Fixture.Clock.UtcNow.AddHours(-1) }, Json, Ct),
            HttpStatusCode.BadRequest,
            "MatchStartsInPast");
    }
}
