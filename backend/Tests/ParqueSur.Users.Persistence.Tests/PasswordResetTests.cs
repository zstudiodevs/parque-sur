using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ParqueSur.Users.Contracts.Dtos;
using ParqueSur.Users.Persistence.Exceptions;

namespace ParqueSur.Users.Persistence.Tests;

/// <summary>Recuperar la contraseña: <c>CreatePasswordReset</c> y <c>ResetPassword</c> de <c>AuthRepository</c>.</summary>
public class PasswordResetTests(UsersDatabaseFixture fixture) : UsersTest(fixture)
{
    private const string NewPassword = "Nueva456?";

    private DateTime InAnHour => Fixture.Clock.UtcNow.AddHours(1);

    private static string H(string label) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(label)));

    private Task<UserDto?> Request(string email, string hash, DateTime? expiresAt = null) =>
        Auth(r => r.CreatePasswordReset(email, hash, expiresAt ?? InAnHour, CancellationToken.None));

    private Task<Guid> Reset(string hash, string password = NewPassword) =>
        Auth(r => r.ResetPassword(hash, password, CancellationToken.None));

    private Task<UserDto> Login(string email, string password) =>
        Auth(r => r.ValidateCredentials(new LoginRequest(email, password), CancellationToken.None));

    /// <summary>Estado de los pedidos del usuario: hash → usado.</summary>
    private Task<Dictionary<string, bool>> ResetsOf(Guid userId) =>
        Db(db => db.PasswordResetTokens.AsNoTracking()
            .Where(t => t.UserId == userId)
            .ToDictionaryAsync(t => t.TokenHash, t => t.UsedAt != null));

    // --- Pedido ----------------------------------------------------------------------------------

    [Theory]
    [InlineData("juana@parquesur.test")]
    [InlineData(" JUANA@ParqueSur.test ")]
    public async Task Create_ExistingUser_SavesTheHashAndReturnsTheUser(string email)
    {
        var id = await CreateUser("juana@parquesur.test");

        var user = await Request(email, H("a"));

        Assert.Equal((id, "Juana", "juana@parquesur.test"), (user!.Id, user.FirstName, user.Email));
        Assert.Equal(new Dictionary<string, bool> { [H("a")] = false }, await ResetsOf(id));
        var created = await Db(db => db.PasswordResetTokens.AsNoTracking().SingleAsync());
        Assert.InRange(created.CreatedAt, Fixture.Clock.UtcNow.AddSeconds(-1), Fixture.Clock.UtcNow);
    }

    [Theory]
    [InlineData("nadie@parquesur.test")]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_UnknownEmail_ReturnsNullAndSavesNothing(string email)
    {
        await CreateUser();

        Assert.Null(await Request(email, H("a")));
        Assert.Equal(0, await Db(db => db.PasswordResetTokens.CountAsync()));
    }

    [Fact]
    public async Task Create_DeletedUser_ReturnsNull()
    {
        var id = await CreateUser();
        await DeleteUser(id);

        Assert.Null(await Request("juana@parquesur.test", H("a")));
    }

    [Fact]
    public async Task Create_AgainTooSoon_ReturnsNullAndKeepsOnlyTheFirst()
    {
        var id = await CreateUser();
        await Request("juana@parquesur.test", H("a"));

        Fixture.Clock.SetUtcNow(Fixture.Clock.UtcNow + TimeSpan.FromMinutes(1));
        Assert.Null(await Request("juana@parquesur.test", H("b")));

        Assert.Equal([H("a")], (await ResetsOf(id)).Keys);
    }

    [Fact]
    public async Task Create_AgainAfterTwoMinutes_SavesAnother()
    {
        var id = await CreateUser();
        await Request("juana@parquesur.test", H("a"));

        Fixture.Clock.SetUtcNow(Fixture.Clock.UtcNow + TimeSpan.FromMinutes(2) + TimeSpan.FromSeconds(1));
        Assert.NotNull(await Request("juana@parquesur.test", H("b")));

        Assert.Equal(2, (await ResetsOf(id)).Count);
    }

    [Fact]
    public async Task Create_ThrottleIsPerUser()
    {
        await CreateUser("juana@parquesur.test");
        await CreateUser("pedro@parquesur.test", "Pedro");
        await Request("juana@parquesur.test", H("a"));

        Assert.NotNull(await Request("pedro@parquesur.test", H("b")));
    }

    // --- Cambio ----------------------------------------------------------------------------------

    [Fact]
    public async Task Reset_ChangesThePasswordAndReturnsTheUser()
    {
        var id = await CreateUser();
        await Request("juana@parquesur.test", H("a"));

        Assert.Equal(id, await Reset(H("a")));

        Assert.Equal(id, (await Login("juana@parquesur.test", NewPassword)).Id);
        await Assert.ThrowsAsync<InvalidCredentialsException>(() => Login("juana@parquesur.test", Password));
    }

    [Fact]
    public async Task Reset_UnlocksALockedAccount()
    {
        var id = await CreateUser();
        await Request("juana@parquesur.test", H("a"));
        for (var i = 0; i < 5; i++)
            await Assert.ThrowsAnyAsync<Exception>(() => Login("juana@parquesur.test", "Otra123!"));
        await Assert.ThrowsAsync<AccountLockedOutException>(() => Login("juana@parquesur.test", Password));

        await Reset(H("a"));

        Assert.Equal(id, (await Login("juana@parquesur.test", NewPassword)).Id);
        var lockout = await Db(db => db.Users.Where(u => u.Id == id).Select(u => new { u.AccessFailedCount, u.LockoutEnd }).SingleAsync());
        Assert.Equal((0, (DateTimeOffset?)null), (lockout.AccessFailedCount, lockout.LockoutEnd));
    }

    [Fact]
    public async Task Reset_UsesTheTokenAndEveryOtherPendingOneOfTheUser()
    {
        var id = await CreateUser("juana@parquesur.test");
        var other = await CreateUser("pedro@parquesur.test", "Pedro");
        await Request("juana@parquesur.test", H("a"));
        Fixture.Clock.SetUtcNow(Fixture.Clock.UtcNow + TimeSpan.FromMinutes(3));
        await Request("juana@parquesur.test", H("b"));
        await Request("pedro@parquesur.test", H("c"));

        await Reset(H("b"));

        Assert.Equal(new Dictionary<string, bool> { [H("a")] = true, [H("b")] = true }, await ResetsOf(id));
        Assert.Equal(new Dictionary<string, bool> { [H("c")] = false }, await ResetsOf(other));
        await Assert.ThrowsAsync<InvalidPasswordResetTokenException>(() => Reset(H("a"), "Otra789$"));
    }

    [Fact]
    public async Task Reset_TwiceWithTheSameToken_Throws()
    {
        await CreateUser();
        await Request("juana@parquesur.test", H("a"));
        await Reset(H("a"));

        await Assert.ThrowsAsync<InvalidPasswordResetTokenException>(() => Reset(H("a"), "Otra789$"));
        await Login("juana@parquesur.test", NewPassword);
    }

    [Fact]
    public async Task Reset_UnknownToken_Throws() =>
        await Assert.ThrowsAsync<InvalidPasswordResetTokenException>(() => Reset(H("nada")));

    [Fact]
    public async Task Reset_Expired_Throws()
    {
        await CreateUser();
        await Request("juana@parquesur.test", H("a"));

        Fixture.Clock.SetUtcNow(Fixture.Clock.UtcNow + TimeSpan.FromHours(1));

        await Assert.ThrowsAsync<InvalidPasswordResetTokenException>(() => Reset(H("a")));
        await Login("juana@parquesur.test", Password);
    }

    [Fact]
    public async Task Reset_DeletedUser_Throws()
    {
        var id = await CreateUser();
        await Request("juana@parquesur.test", H("a"));
        await DeleteUser(id);

        await Assert.ThrowsAsync<InvalidPasswordResetTokenException>(() => Reset(H("a")));
    }

    [Theory]
    [InlineData("corta1!")]
    [InlineData("sinmayusculas1!")]
    [InlineData("")]
    public async Task Reset_WeakPassword_ThrowsAndKeepsTheOldOneAndTheLink(string weak)
    {
        var id = await CreateUser();
        await Request("juana@parquesur.test", H("a"));

        var exception = await Assert.ThrowsAsync<PasswordChangeFailedException>(() => Reset(H("a"), weak));

        Assert.NotEmpty(exception.Errors);
        await Login("juana@parquesur.test", Password);
        Assert.Equal(new Dictionary<string, bool> { [H("a")] = false }, await ResetsOf(id));
        // El mismo enlace sirve para intentar con otra
        Assert.Equal(id, await Reset(H("a")));
    }
}
