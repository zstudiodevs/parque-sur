using ParqueSur.Shared.Enums;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Users.Persistence.Tests;

public class UserDirectoryTests(UsersDatabaseFixture fixture) : UsersTest(fixture)
{
    [Theory]
    [InlineData("juana@parquesur.test")]
    [InlineData("  JUANA@ParqueSur.test ")]
    public async Task FindByEmail_IgnoresCaseAndSpaces(string email)
    {
        var id = await CreateUser("juana@parquesur.test");

        var user = await Directory(d => d.FindByEmail(email, CancellationToken.None));

        Assert.Equal(new UserSummaryDto(id, "Juana", "Pérez", "juana@parquesur.test", new DateOnly(1990, 5, 20), Gender.Female, "+5491123456789"), user);
    }

    [Fact]
    public async Task GetById_CarriesTheWhatsAppConsent()
    {
        var id = await CreateUser();
        Assert.False((await Directory(d => d.GetById(id, CancellationToken.None)))!.WhatsAppConsent);

        await Users(r => r.SetWhatsAppConsent(id, true, CancellationToken.None));

        Assert.True((await Directory(d => d.GetById(id, CancellationToken.None)))!.WhatsAppConsent);
    }

    [Fact]
    public async Task FindByEmail_UnknownOrDeleted_ReturnsNull()
    {
        var id = await CreateUser();
        await DeleteUser(id);

        Assert.Null(await Directory(d => d.FindByEmail("juana@parquesur.test", CancellationToken.None)));
        Assert.Null(await Directory(d => d.FindByEmail("nadie@parquesur.test", CancellationToken.None)));
    }

    [Fact]
    public async Task GetById_ReturnsActiveOnly()
    {
        var id = await CreateUser();
        var deleted = await CreateUser("borrada@parquesur.test");
        await DeleteUser(deleted);

        Assert.Equal(id, (await Directory(d => d.GetById(id, CancellationToken.None)))?.Id);
        Assert.Null(await Directory(d => d.GetById(deleted, CancellationToken.None)));
        Assert.Null(await Directory(d => d.GetById(Guid.NewGuid(), CancellationToken.None)));
    }

    [Fact]
    public async Task GetByIds_NoIds_ReturnsEmpty() =>
        Assert.Empty(await Directory(d => d.GetByIds([], CancellationToken.None)));

    [Fact]
    public async Task GetByIds_ReturnsEachActiveUserOnce()
    {
        var first = await CreateUser("a@parquesur.test");
        var second = await CreateUser("b@parquesur.test");
        var deleted = await CreateUser("c@parquesur.test");
        await DeleteUser(deleted);

        var users = await Directory(d => d.GetByIds([first, second, first, deleted, Guid.NewGuid()], CancellationToken.None));

        // GetByIds no garantiza orden: se compara como conjunto
        Assert.Equal(new[] { first, second }.Order(), users.Select(u => u.Id).Order());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SearchIds_BlankText_ReturnsEmpty(string text)
    {
        await CreateUser();

        Assert.Empty(await Directory(d => d.SearchIds(text, 10, CancellationToken.None)));
    }

    [Fact]
    public async Task SearchIds_MatchesNamesAndEmailOrderedByLastName()
    {
        var gomez = await CreateUser("ana@parquesur.test", "Ana", "Gomez");
        var alvarez = await CreateUser("bruno@parquesur.test", "Bruno", "Alvarez");
        var diaz = await CreateUser("carla.martinez@parquesur.test", "Carla", "Diaz");
        await CreateUser("dario@parquesur.test", "Dario", "Lopes");

        Assert.Equal([alvarez, diaz, gomez], await Directory(d => d.SearchIds("ez", 10, CancellationToken.None)));
        Assert.Equal([gomez], await Directory(d => d.SearchIds(" ANA ", 10, CancellationToken.None)));
        Assert.Equal([alvarez, diaz], await Directory(d => d.SearchIds("ez", 2, CancellationToken.None)));
    }

    [Fact]
    public async Task IdsByGender_ReturnsTheActiveUsersOfThatGender()
    {
        var juana = await CreateUser("juana@parquesur.test");
        var pedro = await Users(r => r.CreateUser(
            NewUser("pedro@parquesur.test", "Pedro") with { Gender = Gender.Male }, CancellationToken.None));
        var deleted = await CreateUser("borrada@parquesur.test", "Borrada");
        await DeleteUser(deleted);

        Assert.Equal([juana], await Directory(d => d.IdsByGender(Gender.Female, CancellationToken.None)));
        Assert.Equal([pedro], await Directory(d => d.IdsByGender(Gender.Male, CancellationToken.None)));
    }

    [Fact]
    public async Task SearchIds_IgnoresCaseInNamesAndEmail()
    {
        var garcia = await CreateUser("Juana.Garcia@parquesur.test", "Juana", "García");

        Assert.Equal([garcia], await Directory(d => d.SearchIds("garcía", 10, CancellationToken.None)));
        Assert.Equal([garcia], await Directory(d => d.SearchIds("JUANA.GARCIA@", 10, CancellationToken.None)));
    }

    [Theory]
    [InlineData("%")]
    [InlineData("_")]
    [InlineData("G_mez")]
    public async Task SearchIds_WildcardsAreLiteral(string text)
    {
        await CreateUser("ana@parquesur.test", "Ana", "Gomez");

        Assert.Empty(await Directory(d => d.SearchIds(text, 10, CancellationToken.None)));
    }

    [Fact]
    public async Task SearchIds_ExcludesDeleted()
    {
        var id = await CreateUser("ana@parquesur.test", "Ana", "Gomez");
        await DeleteUser(id);

        Assert.Empty(await Directory(d => d.SearchIds("Gomez", 10, CancellationToken.None)));
    }
}
