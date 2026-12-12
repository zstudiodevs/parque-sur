using Microsoft.EntityFrameworkCore;
using ParqueSur.Shared.Enums;
using ParqueSur.Users.Contracts.Dtos;
using ParqueSur.Users.Domain.Exceptions;
using ParqueSur.Users.Persistence.Exceptions;

namespace ParqueSur.Users.Persistence.Tests;

public class UsersRepositoryTests(UsersDatabaseFixture fixture) : UsersTest(fixture)
{
    [Fact]
    public async Task CreateUser_PersistsAllData()
    {
        var id = await CreateUser();

        var user = await Users(r => r.GetUserById(id, CancellationToken.None));

        Assert.Equal(
            new UserDto(id, "Juana", "Pérez", "juana@parquesur.test", "Rosario - Av. Siempre Viva 742", "Rosario", "Av. Siempre Viva", "742", null,
                new DateOnly(1990, 5, 20), Gender.Female, "+5491123456789"),
            user with { PrivacyPolicyAcceptedAt = null });
    }

    [Fact]
    public async Task CreateUser_RecordsWhenThePrivacyPolicyWasAccepted()
    {
        var id = await CreateUser();

        var user = await Users(r => r.GetUserById(id, CancellationToken.None));

        Assert.NotNull(user.PrivacyPolicyAcceptedAt);
        Assert.Equal(Fixture.Clock.UtcNow, user.PrivacyPolicyAcceptedAt!.Value, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task CreateUser_PrivacyPolicyNotAccepted_ThrowsAndCreatesNothing()
    {
        var request = NewUser() with { AcceptPrivacyPolicy = false };

        await Assert.ThrowsAsync<PrivacyPolicyNotAcceptedException>(
            () => Users(r => r.CreateUser(request, CancellationToken.None)));

        Assert.Equal(0, await Db(db => db.Users.CountAsync()));
    }

    [Fact]
    public async Task CreateUser_StoresHashedPasswordAndNormalizedFields()
    {
        var id = await CreateUser(email: "Juana@ParqueSur.test");

        var stored = await Db(db => db.Users.AsNoTracking().SingleAsync(u => u.Id == id));

        Assert.NotNull(stored.PasswordHash);
        Assert.DoesNotContain(Password, stored.PasswordHash);
        Assert.Equal("Juana@ParqueSur.test", stored.UserName);
        Assert.Equal("JUANA@PARQUESUR.TEST", stored.NormalizedEmail);
        Assert.Equal("JUANA@PARQUESUR.TEST", stored.NormalizedUserName);
    }

    [Theory]
    [InlineData("juana@parquesur.test")]
    [InlineData("JUANA@parquesur.TEST")]
    public async Task CreateUser_RepeatedEmail_Throws(string email)
    {
        await CreateUser("juana@parquesur.test");

        var exception = await Assert.ThrowsAsync<UserCreationFailedException>(() => CreateUser(email));

        Assert.NotEmpty(exception.Errors);
        Assert.Equal(1, await Db(db => db.Users.CountAsync()));
    }

    [Theory]
    [InlineData("Corta1!")]
    [InlineData("sinmayuscula1!")]
    [InlineData("SinSimbolo123")]
    [InlineData("SINMINUSCULA1!")]
    [InlineData("SinNumero!!")]
    public async Task CreateUser_WeakPassword_Throws(string password)
    {
        var exception = await Assert.ThrowsAsync<UserCreationFailedException>(() => CreateUser(password: password));

        Assert.NotEmpty(exception.Errors);
        Assert.Equal(0, await Db(db => db.Users.CountAsync()));
    }

    // La "ñ" (y cualquier letra con tilde) es una letra: no cuenta como símbolo, y sí como minúscula o mayúscula
    [Theory]
    [InlineData("Mañana2026", "non alphanumeric")]
    [InlineData("mañana_2026", "uppercase")]
    [InlineData("MAÑANA_2026", "lowercase")]
    public async Task CreateUser_LettersWithAccentsAreNotSymbols(string password, string missing)
    {
        var exception = await Assert.ThrowsAsync<UserCreationFailedException>(() => CreateUser(password: password));

        var error = Assert.Single(exception.Errors);
        Assert.Contains(missing, error);
    }

    [Theory]
    [InlineData("Ñandú_2026")]
    [InlineData("ñandúÑ2026!")]
    [InlineData("Juana Pérez 2026")]
    public async Task CreateUser_PasswordWithAccentsAndSymbols_Succeeds(string password)
    {
        await CreateUser(password: password);

        Assert.Equal(1, await Db(db => db.Users.CountAsync()));
    }

    [Fact]
    public async Task CreateUser_InvalidData_ThrowsDomainException() =>
        await Assert.ThrowsAsync<EmailInvalidFormatException>(() => CreateUser(email: "sin-arroba"));

    [Fact]
    public async Task GetUserById_Unknown_Throws() =>
        await Assert.ThrowsAsync<UserNotFoundException>(() => Users(r => r.GetUserById(Guid.NewGuid(), CancellationToken.None)));

    [Fact]
    public async Task GetUserById_Deleted_Throws()
    {
        var id = await CreateUser();
        await DeleteUser(id);

        await Assert.ThrowsAsync<UserNotFoundException>(() => Users(r => r.GetUserById(id, CancellationToken.None)));
    }

    [Fact]
    public async Task UpdateProfile_PersistsChangesButNotEmail()
    {
        var id = await CreateUser();
        UpdateProfileRequest request = new("ana", "GÓMEZ", "calle falsa", "0123", "2a", "funes", new DateOnly(1985, 1, 2), Gender.Male, "+5493411234567");

        var returned = await Users(r => r.UpdateProfile(id, request, CancellationToken.None));

        var read = await Users(r => r.GetUserById(id, CancellationToken.None));
        Assert.Equal(returned, read);
        Assert.Equal(
            new UserDto(id, "Ana", "Gómez", "juana@parquesur.test", "Funes - Calle Falsa 123 - 2A", "Funes", "Calle Falsa", "123", "2A", new DateOnly(1985, 1, 2), Gender.Male, "+5493411234567"),
            read with { PrivacyPolicyAcceptedAt = null });
    }

    [Fact]
    public async Task GetUserById_AccountFromBeforeTheSplitAddress_ReturnsTheOldAddressAsStreet()
    {
        // Las cuentas anteriores a la migración SplitAddress tienen la dirección vieja en Street y sin número
        var id = await CreateUser();
        await Db(db => db.Users.Where(u => u.Id == id).ExecuteUpdateAsync(s => s
            .SetProperty(u => u.Street, "Av. Siempre Viva 742 piso 3")
            .SetProperty(u => u.StreetNumber, (string?)null)
            .SetProperty(u => u.Unit, (string?)null)));

        var user = await Users(r => r.GetUserById(id, CancellationToken.None));

        Assert.Equal(("Av. Siempre Viva 742 piso 3", null, null), (user.Street, user.StreetNumber, user.Unit));
        Assert.Equal("Rosario - Av. Siempre Viva 742 piso 3", user.Address);
    }

    [Fact]
    public async Task UpdateProfile_InvalidData_ThrowsAndKeepsStoredData()
    {
        var id = await CreateUser();
        UpdateProfileRequest request = new("A", "Gómez", "Calle Falsa", "123", null, "Funes", new DateOnly(1985, 1, 2), Gender.Male, "+5493411234567");

        await Assert.ThrowsAsync<FirstNameMinLengthException>(() => Users(r => r.UpdateProfile(id, request, CancellationToken.None)));

        Assert.Equal("Juana", (await Users(r => r.GetUserById(id, CancellationToken.None))).FirstName);
    }

    [Fact]
    public async Task UpdateProfile_UnknownOrDeleted_Throws()
    {
        var id = await CreateUser();
        await DeleteUser(id);
        UpdateProfileRequest request = new("Ana", "Gómez", "Calle Falsa", "123", null, "Funes", new DateOnly(1985, 1, 2), Gender.Male, "+5493411234567");

        await Assert.ThrowsAsync<UserNotFoundException>(() => Users(r => r.UpdateProfile(id, request, CancellationToken.None)));
        await Assert.ThrowsAsync<UserNotFoundException>(() => Users(r => r.UpdateProfile(Guid.NewGuid(), request, CancellationToken.None)));
    }

    [Fact]
    public async Task SetWhatsAppConsent_PersistsTheDate_AndWithdrawingClearsIt()
    {
        var id = await CreateUser();
        Assert.Null((await Users(r => r.GetUserById(id, CancellationToken.None))).WhatsAppConsentAt);

        var accepted = await Users(r => r.SetWhatsAppConsent(id, true, CancellationToken.None));

        Assert.NotNull(accepted.WhatsAppConsentAt);
        Assert.Equal(Fixture.Clock.UtcNow, accepted.WhatsAppConsentAt!.Value, TimeSpan.FromSeconds(1));
        Assert.Equal(accepted.WhatsAppConsentAt, (await Users(r => r.GetUserById(id, CancellationToken.None))).WhatsAppConsentAt);

        await Users(r => r.SetWhatsAppConsent(id, false, CancellationToken.None));

        Assert.Null((await Users(r => r.GetUserById(id, CancellationToken.None))).WhatsAppConsentAt);
    }

    [Fact]
    public async Task SetWhatsAppConsent_UnknownOrDeleted_Throws()
    {
        var id = await CreateUser();
        await DeleteUser(id);

        await Assert.ThrowsAsync<UserNotFoundException>(() => Users(r => r.SetWhatsAppConsent(id, true, CancellationToken.None)));
        await Assert.ThrowsAsync<UserNotFoundException>(() => Users(r => r.SetWhatsAppConsent(Guid.NewGuid(), true, CancellationToken.None)));
    }
}
