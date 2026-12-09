using System.Net;
using System.Net.Http.Json;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Shared.Pagination;

namespace ParqueSur.API.Tests;

/// <summary>Subcomisión de un deporte de punta a punta: la asigna la Secretaría y gestiona partidos y entrenamientos.</summary>
public class CommitteeEndpointsTests(ApiFixture fixture) : ApiTest(fixture)
{
    [Fact]
    public async Task Committee_ManagesEveryCategoryOfItsSport_UntilItEnds()
    {
        var admin = await SignInAdmin();
        var secretary = await SignInSecretary();
        var plan = await CreatePlan(admin.Client);
        var (hockey, hockeyFirst) = await CreateSport(admin.Client);
        var (_, footballFirst) = await CreateSport(admin.Client, "Fútbol");
        var member = await SignIn("comision@parquesur.test", "Carla");
        await ActiveMembership(admin.Client, member, plan.Id);

        // Sin subcomisión no gestiona nada
        Assert.Empty((await Read<CommitteeDashboardDto>(await member.Client.GetAsync("/api/Committees/me", Ct))).Sports);
        var training = new CreateTrainingSlotRequest(hockeyFirst.Id, DayOfWeek.Tuesday, new TimeOnly(18, 0), new TimeOnly(19, 30), null);
        await Problem(await member.Client.PostAsJsonAsync("/api/Trainings", training, Json, Ct), HttpStatusCode.Forbidden, "NotMatchManager");

        // La Secretaría la suma a la subcomisión de hockey: le llega el aviso
        var assignment = await Read<CommitteeAssignmentDto>(await secretary.Client.PostAsJsonAsync(
            "/api/Committees", new AssignCommitteeRequest(member.Email, hockey.Id, null), Json, Ct));
        Assert.Equal(("Hockey", "Carla", true), (assignment.SportName, assignment.FirstName, assignment.IsCurrent));
        var notification = (await Read<PagedResult<NotificationDto>>(await member.Client.GetAsync("/api/Notifications", Ct))).Items[0];
        Assert.Equal((NotificationType.CommitteeAssigned, "/committee"), (notification.Type, notification.Link));
        Assert.Equal([assignment.Id], (await Read<IReadOnlyList<CommitteeAssignmentDto>>(
            await admin.Client.GetAsync($"/api/Committees?sportId={hockey.Id}", Ct))).Select(a => a.Id));
        await Problem(
            await secretary.Client.PostAsJsonAsync("/api/Committees", new AssignCommitteeRequest(member.Email, hockey.Id, null), Json, Ct),
            HttpStatusCode.Conflict,
            "CommitteeAlreadyAssigned");

        // Su panel, el plantel (sin rol de entrenador), partidos y entrenamientos de hockey
        var dashboard = Assert.Single((await Read<CommitteeDashboardDto>(await member.Client.GetAsync("/api/Committees/me", Ct))).Sports);
        Assert.Equal((hockey.Id, hockeyFirst.Id), (dashboard.SportId, Assert.Single(dashboard.Categories).CategoryId));
        var roster = await Read<CoachRosterDto>(await member.Client.GetAsync($"/api/Coaches/me/categories/{hockeyFirst.Id}/players", Ct));
        Assert.Null(roster.Role);
        await Read<TrainingSlotDto>(await member.Client.PostAsJsonAsync("/api/Trainings", training, Json, Ct), HttpStatusCode.Created);
        var match = await Read<MatchDto>(await member.Client.PostAsJsonAsync("/api/Matches",
            new CreateMatchRequest(hockeyFirst.Id, Fixture.Clock.UtcNow.AddDays(6), null, "Club Atlético", true, null, null, []), Json, Ct),
            HttpStatusCode.Created);
        Assert.True(match.CanManage);
        Assert.Equal([match.Id], (await Read<IReadOnlyList<MatchDto>>(await member.Client.GetAsync("/api/Matches/me", Ct))).Select(m => m.Id));

        // Otro deporte, no
        await Problem(
            await member.Client.PostAsJsonAsync("/api/Trainings", training with { CategoryId = footballFirst.Id }, Json, Ct),
            HttpStatusCode.Forbidden,
            "NotMatchManager");
        await Problem(
            await member.Client.GetAsync($"/api/Coaches/me/categories/{footballFirst.Id}/players", Ct),
            HttpStatusCode.Forbidden,
            "NotCoachOfCategory");

        // Al quitarla (empezaba hoy: se borra) deja de gestionar
        await AssertStatus(await secretary.Client.PostAsync($"/api/Committees/{assignment.Id}/end", null, Ct), HttpStatusCode.NoContent);
        await Problem(await member.Client.GetAsync($"/api/Matches?categoryId={hockeyFirst.Id}", Ct), HttpStatusCode.Forbidden, "NotMatchManager");
        Assert.Empty((await Read<CommitteeDashboardDto>(await member.Client.GetAsync("/api/Committees/me", Ct))).Sports);
    }

    [Fact]
    public async Task Assign_NotAMember_ReturnsValidation()
    {
        var admin = await SignInAdmin();
        var (hockey, _) = await CreateSport(admin.Client);
        var user = await SignIn("juana@parquesur.test", "Juana");

        await Problem(
            await admin.Client.PostAsJsonAsync("/api/Committees", new AssignCommitteeRequest(user.Email, hockey.Id, null), Json, Ct),
            HttpStatusCode.BadRequest,
            "CommitteeNotActiveMember");
    }
}
