using ParqueSur.Users.Domain.Entities;

namespace ParqueSur.Users.Domain.Tests;

public class RefreshTokenTests
{
    private static readonly DateTime Now = new(2026, 9, 27, 15, 0, 0, DateTimeKind.Utc);

    private static RefreshToken Create(TimeSpan expiresIn) => RefreshToken.Create(Guid.NewGuid(), "hash", Now.Add(expiresIn));

    [Fact]
    public void NotRevokedAndNotExpired_IsActive()
    {
        var token = Create(TimeSpan.FromDays(7));

        Assert.True(token.IsActiveAt(Now));
        Assert.False(token.IsRevoked);
    }

    [Fact]
    public void AtExpiration_IsNotActive()
    {
        var token = Create(TimeSpan.FromDays(7));

        Assert.True(token.IsActiveAt(Now.AddDays(7).AddTicks(-1)));
        Assert.False(token.IsActiveAt(Now.AddDays(7)));
    }

    [Fact]
    public void Revoke_DeactivatesTokenAtThatInstant()
    {
        var token = Create(TimeSpan.FromDays(7));

        token.Revoke(Now);

        Assert.True(token.IsRevoked);
        Assert.False(token.IsActiveAt(Now));
        Assert.Equal(Now, token.RevokedAt);
    }

    [Fact]
    public void Revoke_Twice_KeepsFirstRevocationDate()
    {
        var token = Create(TimeSpan.FromDays(7));
        token.Revoke(Now);

        token.Revoke(Now.AddHours(1));

        Assert.Equal(Now, token.RevokedAt);
    }
}
