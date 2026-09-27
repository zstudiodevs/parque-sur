namespace ParqueSur.Users.Domain.Entities;

internal class RefreshToken
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; } = null;

    public bool IsRevoked => RevokedAt is not null;
    public bool IsActiveAt(DateTime now) => !IsRevoked && ExpiresAt > now;

    private RefreshToken() { }
    public static RefreshToken Create(Guid userId, string tokenHash, DateTime expiresAt) => new()
    {
        UserId = userId,
        TokenHash = tokenHash,
        ExpiresAt = expiresAt,
    };

    public void Revoke(DateTime now)
    {
        RevokedAt ??= now;
    }
}
