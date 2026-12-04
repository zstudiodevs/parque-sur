using ParqueSur.Users.Contracts.Authorization;
using ParqueSur.Users.Contracts.Repositories;
using ParqueSur.Users.Persistence.Exceptions;

namespace ParqueSur.Users.Persistence.Tests;

public class StaffRepositoryTests(UsersDatabaseFixture fixture) : UsersTest(fixture)
{
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await SeedRoles();
    }

    private Task<T> Staff<T>(Func<IStaffRepository, Task<T>> action) => Fixture.Run(action);

    private Task Staff(Func<IStaffRepository, Task> action) => Fixture.Run(action);

    [Fact]
    public async Task GetStaff_NoRoles_ReturnsEmpty()
    {
        await CreateUser();

        Assert.Empty(await Staff(r => r.GetStaff(CancellationToken.None)));
    }

    [Theory]
    [InlineData("Secretary", "Secretary")]
    [InlineData("secretary", "Secretary")]
    [InlineData(" ADMIN ", "Admin")]
    public async Task AssignRole_ByEmail_UsesTheCanonicalRoleName(string role, string expected)
    {
        var id = await CreateUser();

        var member = await Staff(r => r.AssignRole("  JUANA@parquesur.test ", role, CancellationToken.None));

        Assert.Equal((id, "Juana", "Pérez", "juana@parquesur.test"), (member.UserId, member.FirstName, member.LastName, member.Email));
        Assert.Equal([expected], member.Roles);
    }

    [Fact]
    public async Task GetStaff_ListsEachUserOnceWithAdminFirst_ByLastName()
    {
        var juana = await CreateUser("juana@parquesur.test", "Juana", "Pérez");
        var ana = await CreateUser("ana@parquesur.test", "Ana", "Álvarez");
        await CreateUser("socio@parquesur.test", "Socio", "Común");
        await Staff(r => r.AssignRole("juana@parquesur.test", Roles.Secretary, CancellationToken.None));
        await Staff(r => r.AssignRole("juana@parquesur.test", Roles.Admin, CancellationToken.None));
        await Staff(r => r.AssignRole("ana@parquesur.test", Roles.Secretary, CancellationToken.None));

        var staff = await Staff(r => r.GetStaff(CancellationToken.None));

        Assert.Equal([ana, juana], staff.Select(s => s.UserId));
        Assert.Equal([Roles.Admin, Roles.Secretary], staff[1].Roles);
    }

    [Fact]
    public async Task GetStaff_SkipsDeletedUsers()
    {
        var id = await CreateUser();
        await Staff(r => r.AssignRole("juana@parquesur.test", Roles.Secretary, CancellationToken.None));
        await DeleteUser(id);

        Assert.Empty(await Staff(r => r.GetStaff(CancellationToken.None)));
    }

    [Fact]
    public async Task AssignRole_Twice_ThrowsAlreadyAssigned()
    {
        await CreateUser();
        await Staff(r => r.AssignRole("juana@parquesur.test", Roles.Secretary, CancellationToken.None));

        await Assert.ThrowsAsync<StaffRoleAlreadyAssignedException>(() =>
            Staff(r => r.AssignRole("juana@parquesur.test", Roles.Secretary, CancellationToken.None)));
    }

    [Fact]
    public async Task AssignRole_UnknownRole_Throws()
    {
        await CreateUser();

        await Assert.ThrowsAsync<StaffRoleUnknownException>(() =>
            Staff(r => r.AssignRole("juana@parquesur.test", "Coach", CancellationToken.None)));
    }

    [Fact]
    public async Task AssignRole_UnknownOrDeletedUser_ThrowsNotFound()
    {
        var id = await CreateUser();
        await DeleteUser(id);

        await Assert.ThrowsAsync<StaffUserNotFoundException>(() =>
            Staff(r => r.AssignRole("juana@parquesur.test", Roles.Secretary, CancellationToken.None)));
        await Assert.ThrowsAsync<StaffUserNotFoundException>(() =>
            Staff(r => r.AssignRole("nadie@parquesur.test", Roles.Secretary, CancellationToken.None)));
    }

    [Fact]
    public async Task RemoveRole_KeepsTheOtherRoles()
    {
        var actor = await CreateUser("admin@parquesur.test", "Admin");
        var id = await CreateUser();
        await Staff(r => r.AssignRole("juana@parquesur.test", Roles.Admin, CancellationToken.None));
        await Staff(r => r.AssignRole("juana@parquesur.test", Roles.Secretary, CancellationToken.None));

        await Staff(r => r.RemoveRole(actor, id, "admin", CancellationToken.None));

        var staff = await Staff(r => r.GetStaff(CancellationToken.None));
        Assert.Equal([Roles.Secretary], Assert.Single(staff).Roles);
    }

    [Fact]
    public async Task RemoveRole_OwnAdmin_Throws()
    {
        var id = await CreateUser();
        await Staff(r => r.AssignRole("juana@parquesur.test", Roles.Admin, CancellationToken.None));

        await Assert.ThrowsAsync<CannotRemoveOwnAdminException>(() =>
            Staff(r => r.RemoveRole(id, id, Roles.Admin, CancellationToken.None)));
        Assert.Single(await Staff(r => r.GetStaff(CancellationToken.None)));
    }

    [Fact]
    public async Task RemoveRole_OwnSecretary_IsAllowed()
    {
        var id = await CreateUser();
        await Staff(r => r.AssignRole("juana@parquesur.test", Roles.Secretary, CancellationToken.None));

        await Staff(r => r.RemoveRole(id, id, Roles.Secretary, CancellationToken.None));

        Assert.Empty(await Staff(r => r.GetStaff(CancellationToken.None)));
    }

    [Fact]
    public async Task RemoveRole_NotAssigned_ThrowsNotAssigned()
    {
        var id = await CreateUser();

        await Assert.ThrowsAsync<StaffRoleNotAssignedException>(() =>
            Staff(r => r.RemoveRole(Guid.NewGuid(), id, Roles.Secretary, CancellationToken.None)));
    }

    [Fact]
    public async Task RemoveRole_UnknownUser_ThrowsNotFound() =>
        await Assert.ThrowsAsync<StaffUserNotFoundException>(() =>
            Staff(r => r.RemoveRole(Guid.NewGuid(), Guid.NewGuid(), Roles.Secretary, CancellationToken.None)));
}
