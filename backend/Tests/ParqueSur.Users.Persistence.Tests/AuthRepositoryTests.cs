using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ParqueSur.Users.Contracts.Authorization;
using ParqueSur.Users.Contracts.Dtos;
using ParqueSur.Users.Persistence.Exceptions;

namespace ParqueSur.Users.Persistence.Tests;

public class AuthRepositoryTests(UsersDatabaseFixture fixture) : UsersTest(fixture)
{
    private DateTime InAWeek => Fixture.Clock.UtcNow.AddDays(7);

    /// <summary>Hash como el que guarda la aplicación (SHA-256 en hex, columna de largo fijo 64) de una etiqueta legible.</summary>
    private static string H(string label) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(label)));

    private Task<UserDto> Login(string email, string password) =>
        Auth(r => r.ValidateCredentials(new LoginRequest(email, password), CancellationToken.None));

    private Task AddToken(Guid userId, string hash, DateTime? expiresAt = null) =>
        Auth(r => r.AddRefreshToken(userId, hash, expiresAt ?? InAWeek, CancellationToken.None));

    private Task<UserDto> Rotate(string oldHash, string newHash) =>
        Auth(r => r.RotateRefreshToken(oldHash, newHash, InAWeek, CancellationToken.None));

    /// <summary>Estado de cada token del usuario: hash → revocado.</summary>
    private Task<Dictionary<string, bool>> TokensOf(Guid userId) =>
        Db(db => db.RefreshTokens.AsNoTracking()
            .Where(t => t.UserId == userId)
            .ToDictionaryAsync(t => t.TokenHash, t => t.RevokedAt != null));

    // --- Login -----------------------------------------------------------------------------------

    [Theory]
    [InlineData("juana@parquesur.test")]
    [InlineData("JUANA@ParqueSur.test")]
    public async Task ValidateCredentials_Valid_ReturnsUserAndRegistersLogin(string email)
    {
        var id = await CreateUser("juana@parquesur.test");

        var user = await Login(email, Password);

        Assert.Equal(id, user.Id);
        Assert.NotNull(await Db(db => db.Users.Where(u => u.Id == id).Select(u => u.LastLoginAt).SingleAsync()));
    }

    [Fact]
    public async Task ValidateCredentials_WrongPassword_Throws()
    {
        var id = await CreateUser();

        await Assert.ThrowsAsync<InvalidCredentialsException>(() => Login("juana@parquesur.test", "Otra123!"));
        Assert.Null(await Db(db => db.Users.Where(u => u.Id == id).Select(u => u.LastLoginAt).SingleAsync()));
    }

    [Fact]
    public async Task ValidateCredentials_UnknownEmail_Throws() =>
        await Assert.ThrowsAsync<InvalidCredentialsException>(() => Login("nadie@parquesur.test", Password));

    [Fact]
    public async Task ValidateCredentials_DeletedUser_Throws()
    {
        var id = await CreateUser();
        await DeleteUser(id);

        await Assert.ThrowsAsync<InvalidCredentialsException>(() => Login("juana@parquesur.test", Password));
    }

    // --- Bloqueo por contraseñas incorrectas -----------------------------------------------------

    private async Task FailLogins(string email, int times)
    {
        for (var i = 0; i < times; i++)
            await Assert.ThrowsAnyAsync<Exception>(() => Login(email, "Otra123!"));
    }

    private async Task<(int Failed, DateTimeOffset? LockoutEnd)> LockoutOf(Guid userId)
    {
        var row = await Db(db => db.Users.Where(u => u.Id == userId)
            .Select(u => new { u.AccessFailedCount, u.LockoutEnd })
            .SingleAsync());
        return (row.AccessFailedCount, row.LockoutEnd);
    }

    [Fact]
    public async Task ValidateCredentials_FifthWrongPassword_LocksTheAccount()
    {
        var id = await CreateUser();
        await FailLogins("juana@parquesur.test", 4);

        var exception = await Assert.ThrowsAsync<AccountLockedOutException>(() => Login("juana@parquesur.test", "Otra123!"));

        var (_, lockoutEnd) = await LockoutOf(id);
        Assert.NotNull(lockoutEnd);
        // La base guarda microsegundos: la excepción trae el valor en memoria, con ticks
        Assert.InRange(exception.LockoutEnd!.Value, lockoutEnd.Value.AddMilliseconds(-1), lockoutEnd.Value.AddMilliseconds(1));
        // 15 minutos desde ahora (Identity usa el reloj del sistema, no el de los tests)
        Assert.InRange(lockoutEnd.Value - DateTimeOffset.UtcNow, TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15));
    }

    [Fact]
    public async Task ValidateCredentials_LockedAccount_RejectsEvenTheRightPassword()
    {
        var id = await CreateUser();
        await FailLogins("juana@parquesur.test", 5);

        await Assert.ThrowsAsync<AccountLockedOutException>(() => Login("juana@parquesur.test", Password));
        Assert.Null(await Db(db => db.Users.Where(u => u.Id == id).Select(u => u.LastLoginAt).SingleAsync()));
    }

    [Fact]
    public async Task ValidateCredentials_RightPassword_ResetsTheFailedCount()
    {
        var id = await CreateUser();
        await FailLogins("juana@parquesur.test", 4);

        await Login("juana@parquesur.test", Password);
        await FailLogins("juana@parquesur.test", 4);

        Assert.Equal((4, (DateTimeOffset?)null), await LockoutOf(id));
        Assert.Equal(id, (await Login("juana@parquesur.test", Password)).Id);
    }

    [Fact]
    public async Task ValidateCredentials_AfterTheLockoutEnds_AcceptsTheRightPassword()
    {
        var id = await CreateUser();
        await FailLogins("juana@parquesur.test", 5);
        await Db(db => db.Users.Where(u => u.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.LockoutEnd, DateTimeOffset.UtcNow.AddSeconds(-1))));

        Assert.Equal(id, (await Login("juana@parquesur.test", Password)).Id);
        Assert.Equal(0, (await LockoutOf(id)).Failed);
    }

    [Fact]
    public async Task ValidateCredentials_UnknownEmail_DoesNotLockAnything()
    {
        var id = await CreateUser();

        for (var i = 0; i < 6; i++)
            await Assert.ThrowsAsync<InvalidCredentialsException>(() => Login("nadie@parquesur.test", Password));

        Assert.Equal((0, (DateTimeOffset?)null), await LockoutOf(id));
    }

    // --- Contraseña y roles ----------------------------------------------------------------------

    [Fact]
    public async Task ChangePassword_OnlyNewPasswordWorksAfterwards()
    {
        var id = await CreateUser();

        await Auth(r => r.ChangePassword(id, new ChangePasswordRequest(Password, "Nueva456?"), CancellationToken.None));

        await Assert.ThrowsAsync<InvalidCredentialsException>(() => Login("juana@parquesur.test", Password));
        Assert.Equal(id, (await Login("juana@parquesur.test", "Nueva456?")).Id);
    }

    [Fact]
    public async Task ChangePassword_WrongCurrent_Throws()
    {
        var id = await CreateUser();

        var exception = await Assert.ThrowsAsync<PasswordChangeFailedException>(() =>
            Auth(r => r.ChangePassword(id, new ChangePasswordRequest("Otra123!", "Nueva456?"), CancellationToken.None)));

        Assert.NotEmpty(exception.Errors);
        Assert.Equal(id, (await Login("juana@parquesur.test", Password)).Id);
    }

    [Fact]
    public async Task ChangePassword_WeakNewPassword_Throws()
    {
        var id = await CreateUser();

        await Assert.ThrowsAsync<PasswordChangeFailedException>(() =>
            Auth(r => r.ChangePassword(id, new ChangePasswordRequest(Password, "corta"), CancellationToken.None)));
    }

    [Fact]
    public async Task ChangePassword_UnknownOrDeleted_Throws()
    {
        var id = await CreateUser();
        await DeleteUser(id);
        ChangePasswordRequest request = new(Password, "Nueva456?");

        await Assert.ThrowsAsync<UserNotFoundException>(() => Auth(r => r.ChangePassword(id, request, CancellationToken.None)));
        await Assert.ThrowsAsync<UserNotFoundException>(() => Auth(r => r.ChangePassword(Guid.NewGuid(), request, CancellationToken.None)));
    }

    [Fact]
    public async Task GetUserRoles_WithoutRoles_ReturnsEmpty()
    {
        var id = await CreateUser();

        Assert.Empty(await Auth(r => r.GetUserRoles(id, CancellationToken.None)));
    }

    [Fact]
    public async Task GetUserRoles_ReturnsAssignedRoles()
    {
        var id = await CreateUser();
        await SeedRoles();
        await Identity(async userManager =>
            await userManager.AddToRoleAsync((await userManager.FindByIdAsync(id.ToString()))!, Roles.Admin));

        Assert.Equal([Roles.Admin], await Auth(r => r.GetUserRoles(id, CancellationToken.None)));
    }

    [Fact]
    public async Task GetUserRoles_UnknownOrDeleted_Throws()
    {
        var id = await CreateUser();
        await DeleteUser(id);

        await Assert.ThrowsAsync<UserNotFoundException>(() => Auth(r => r.GetUserRoles(id, CancellationToken.None)));
        await Assert.ThrowsAsync<UserNotFoundException>(() => Auth(r => r.GetUserRoles(Guid.NewGuid(), CancellationToken.None)));
    }

    // --- Refresh tokens --------------------------------------------------------------------------

    [Fact]
    public async Task RotateRefreshToken_RevokesOldAndStoresNew()
    {
        var id = await CreateUser();
        await AddToken(id, H("hash-1"));

        var user = await Rotate(H("hash-1"), H("hash-2"));

        Assert.Equal(id, user.Id);
        Assert.Equal(new Dictionary<string, bool> { [H("hash-1")] = true, [H("hash-2")] = false }, await TokensOf(id));
    }

    [Fact]
    public async Task RotateRefreshToken_NewTokenCanBeRotatedAgain()
    {
        var id = await CreateUser();
        await AddToken(id, H("hash-1"));
        await Rotate(H("hash-1"), H("hash-2"));

        await Rotate(H("hash-2"), H("hash-3"));

        Assert.Equal(new Dictionary<string, bool> { [H("hash-1")] = true, [H("hash-2")] = true, [H("hash-3")] = false }, await TokensOf(id));
    }

    [Fact]
    public async Task RotateRefreshToken_UnknownHash_Throws() =>
        await Assert.ThrowsAsync<InvalidRefreshTokenException>(() => Rotate(H("no-existe"), H("hash-2")));

    [Fact]
    public async Task RotateRefreshToken_Expired_ThrowsWithoutRevokingOthers()
    {
        var id = await CreateUser();
        await AddToken(id, H("vencido"), Fixture.Clock.UtcNow.AddMinutes(-1));
        await AddToken(id, H("vigente"));

        await Assert.ThrowsAsync<InvalidRefreshTokenException>(() => Rotate(H("vencido"), H("hash-2")));

        Assert.Equal(new Dictionary<string, bool> { [H("vencido")] = false, [H("vigente")] = false }, await TokensOf(id));
    }

    [Fact]
    public async Task RotateRefreshToken_ReusedToken_RevokesAllTokensOfThatUserOnly()
    {
        var id = await CreateUser();
        var otherId = await CreateUser("otra@parquesur.test");
        await AddToken(id, H("hash-1"));
        await Rotate(H("hash-1"), H("hash-2"));
        await AddToken(id, H("otra-sesion"));
        await AddToken(otherId, H("de-otro"));

        await Assert.ThrowsAsync<InvalidRefreshTokenException>(() => Rotate(H("hash-1"), H("hash-robado")));

        Assert.Equal(
            new Dictionary<string, bool> { [H("hash-1")] = true, [H("hash-2")] = true, [H("otra-sesion")] = true },
            await TokensOf(id));
        Assert.Equal(new Dictionary<string, bool> { [H("de-otro")] = false }, await TokensOf(otherId));
    }

    [Fact]
    public async Task RotateRefreshToken_DeletedUser_ThrowsAndRevokesToken()
    {
        var id = await CreateUser();
        await AddToken(id, H("hash-1"));
        await DeleteUser(id);

        await Assert.ThrowsAsync<InvalidRefreshTokenException>(() => Rotate(H("hash-1"), H("hash-2")));

        Assert.Equal(new Dictionary<string, bool> { [H("hash-1")] = true }, await TokensOf(id));
    }

    [Fact]
    public async Task RevokeRefreshToken_RevokesOnlyThatToken()
    {
        var id = await CreateUser();
        await AddToken(id, H("hash-1"));
        await AddToken(id, H("hash-2"));

        await Auth(r => r.RevokeRefreshToken(id, H("hash-1"), CancellationToken.None));
        await Auth(r => r.RevokeRefreshToken(id, H("hash-1"), CancellationToken.None));

        Assert.Equal(new Dictionary<string, bool> { [H("hash-1")] = true, [H("hash-2")] = false }, await TokensOf(id));
    }

    [Fact]
    public async Task RevokeRefreshToken_OfAnotherUserOrUnknown_DoesNothing()
    {
        var id = await CreateUser();
        var otherId = await CreateUser("otra@parquesur.test");
        await AddToken(id, H("hash-1"));

        await Auth(r => r.RevokeRefreshToken(otherId, H("hash-1"), CancellationToken.None));
        await Auth(r => r.RevokeRefreshToken(id, H("no-existe"), CancellationToken.None));

        Assert.Equal(new Dictionary<string, bool> { [H("hash-1")] = false }, await TokensOf(id));
    }

    [Fact]
    public async Task RevokeAllRefreshTokens_RevokesOnlyThatUserAndKeepsFirstRevocationDate()
    {
        var id = await CreateUser();
        var otherId = await CreateUser("otra@parquesur.test");
        await AddToken(id, H("hash-1"));
        await AddToken(id, H("hash-2"));
        await AddToken(otherId, H("de-otro"));
        await Auth(r => r.RevokeRefreshToken(id, H("hash-1"), CancellationToken.None));
        var firstRevokedAt = await Db(db => db.RefreshTokens.Where(t => t.TokenHash == H("hash-1")).Select(t => t.RevokedAt).SingleAsync());

        await Auth(r => r.RevokeAllRefreshTokens(id, CancellationToken.None));

        Assert.Equal(new Dictionary<string, bool> { [H("hash-1")] = true, [H("hash-2")] = true }, await TokensOf(id));
        Assert.Equal(new Dictionary<string, bool> { [H("de-otro")] = false }, await TokensOf(otherId));
        Assert.Equal(firstRevokedAt, await Db(db => db.RefreshTokens.Where(t => t.TokenHash == H("hash-1")).Select(t => t.RevokedAt).SingleAsync()));
    }
}
