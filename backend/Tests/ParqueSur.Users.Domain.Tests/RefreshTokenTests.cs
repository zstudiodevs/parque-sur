using ParqueSur.Users.Domain.Entities;

namespace ParqueSur.Users.Domain.Tests;

public class RefreshTokenTests
{
    private static RefreshToken Create(TimeSpan expiresIn) =>
        RefreshToken.Create(Guid.NewGuid(), "hash", DateTime.UtcNow.Add(expiresIn));

    [Fact]
    public void NotRevokedAndNotExpired_IsActive()
    {
        var token = Create(TimeSpan.FromDays(7));

        Assert.True(token.IsActive);
        Assert.False(token.IsRevoked);
    }

    [Fact]
    public void Expired_IsNotActive() =>
        Assert.False(Create(TimeSpan.FromSeconds(-1)).IsActive);

    [Fact]
    public void Revoke_DeactivatesToken()
    {
        var token = Create(TimeSpan.FromDays(7));

        token.Revoke();

        Assert.True(token.IsRevoked);
        Assert.False(token.IsActive);
        Assert.NotNull(token.RevokedAt);
    }

    [Fact]
    public void Revoke_Twice_KeepsFirstRevocationDate()
    {
        var token = Create(TimeSpan.FromDays(7));
        token.Revoke();
        var revokedAt = token.RevokedAt;

        token.Revoke();

        Assert.Equal(revokedAt, token.RevokedAt);
    }
}
