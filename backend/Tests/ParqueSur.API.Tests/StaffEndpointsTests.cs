using System.Net;
using System.Net.Http.Json;
using ParqueSur.Users.Contracts.Authorization;
using ParqueSur.Users.Contracts.Dtos;

namespace ParqueSur.API.Tests;

/// <summary>Personal del club (<c>/api/Staff</c>): el Admin da y quita los roles; el cambio se ve en el siguiente login.</summary>
public class StaffEndpointsTests(ApiFixture fixture) : ApiTest(fixture)
{
    [Fact]
    public async Task Assign_Secretary_GivesAccessToTheOfficeAfterLogin()
    {
        var admin = await SignInAdmin();
        var juana = await SignIn("juana@parquesur.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await juana.Client.GetAsync("/api/Memberships", Ct)).StatusCode);

        var member = await Read<StaffMemberDto>(await admin.Client.PostAsJsonAsync(
            "/api/Staff", new AssignStaffRoleRequest("juana@parquesur.test", "secretary"), Json, Ct));

        Assert.Equal(juana.UserId, member.UserId);
        Assert.Equal([Roles.Secretary], member.Roles);
        var tokens = await Login("juana@parquesur.test");
        await AssertStatus(await WithToken(tokens.AccessToken).GetAsync("/api/Memberships", Ct), HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetStaff_ListsTheUsersWithRoles()
    {
        var admin = await SignInAdmin();
        var secretary = await SignInSecretary();
        await SignIn("juana@parquesur.test");

        var staff = await Read<List<StaffMemberDto>>(await admin.Client.GetAsync("/api/Staff", Ct));

        Assert.Equal(
            [(admin.UserId, Roles.Admin), (secretary.UserId, Roles.Secretary)],
            staff.Select(s => (s.UserId, Assert.Single(s.Roles))).OrderBy(s => s.Item2));
    }

    [Fact]
    public async Task Assign_Errors()
    {
        var admin = await SignInAdmin();

        await Problem(await admin.Client.PostAsJsonAsync("/api/Staff", new AssignStaffRoleRequest("nadie@parquesur.test", Roles.Secretary), Json, Ct),
            HttpStatusCode.NotFound, "StaffUserNotFound");
        await Problem(await admin.Client.PostAsJsonAsync("/api/Staff", new AssignStaffRoleRequest(admin.Email, "Coach"), Json, Ct),
            HttpStatusCode.BadRequest, "StaffRoleUnknown");
        await Problem(await admin.Client.PostAsJsonAsync("/api/Staff", new AssignStaffRoleRequest(admin.Email, Roles.Admin), Json, Ct),
            HttpStatusCode.Conflict, "StaffRoleAlreadyAssigned");
    }

    [Fact]
    public async Task Remove_TakesTheRoleAway()
    {
        var admin = await SignInAdmin();
        var secretary = await SignInSecretary();

        var response = await admin.Client.DeleteAsync($"/api/Staff/{secretary.UserId}/roles/{Roles.Secretary}", Ct);

        await AssertStatus(response, HttpStatusCode.NoContent);
        var tokens = await Login(secretary.Email);
        Assert.Equal(HttpStatusCode.Forbidden, (await WithToken(tokens.AccessToken).GetAsync("/api/Memberships", Ct)).StatusCode);
        await Problem(await admin.Client.DeleteAsync($"/api/Staff/{secretary.UserId}/roles/{Roles.Secretary}", Ct),
            HttpStatusCode.NotFound, "StaffRoleNotAssigned");
    }

    [Fact]
    public async Task Remove_OwnAdmin_ReturnsBadRequest()
    {
        var admin = await SignInAdmin();

        var response = await admin.Client.DeleteAsync($"/api/Staff/{admin.UserId}/roles/{Roles.Admin}", Ct);

        await Problem(response, HttpStatusCode.BadRequest, "CannotRemoveOwnAdmin");
    }
}
