using System.Net;
using System.Net.Http.Json;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;

namespace ParqueSur.API.Tests;

/// <summary>Plantel de la categoría para el entrenador, de punta a punta (Members + Users + Sports).</summary>
public class CoachRosterEndpointsTests(ApiFixture fixture) : ApiTest(fixture)
{
    [Fact]
    public async Task Coach_SeesPlayersOfTheirCategory_OthersAreForbidden()
    {
        var admin = await SignInAdmin();
        var plan = await CreatePlan(admin.Client);
        var (_, category) = await CreateSport(admin.Client);
        var coach = await SignIn("coach@parquesur.test", "Carla");
        await ActiveMembership(admin.Client, coach, plan.Id);
        var player = await SignIn("juana@parquesur.test", "Juana");
        var membership = await ActiveMembership(admin.Client, player, plan.Id);
        await Read<MembershipDto>(await admin.Client.PostAsJsonAsync(
            $"/api/Memberships/{membership.Id}/members/{membership.Members[0].Id}/enrollments", new EnrollRequest(category.Id), Json, Ct));
        await Read<CoachAssignmentDto>(await admin.Client.PostAsJsonAsync(
            "/api/Coaches", new AssignCoachRequest(coach.Email, category.Id, CoachRole.HeadCoach, null), Json, Ct));

        var roster = await Read<CoachRosterDto>(await coach.Client.GetAsync($"/api/Coaches/me/categories/{category.Id}/players", Ct));

        Assert.Equal((category.Name, CoachRole.HeadCoach, 1, 0), (roster.CategoryName, roster.Role, roster.ActiveCount, roster.PendingCount));
        var juana = Assert.Single(roster.Players);
        Assert.Equal(
            ("Juana", player.Email, "+5491123456789", EnrollmentStatus.Active, (RosterContactDto?)null),
            (juana.FirstName, juana.Email, juana.PhoneNumber, juana.Status, juana.Guardian));

        // Un socio que no la entrena (el propio jugador) no ve el plantel
        await Problem(
            await player.Client.GetAsync($"/api/Coaches/me/categories/{category.Id}/players", Ct),
            HttpStatusCode.Forbidden,
            "NotCoachOfCategory");
    }
}
