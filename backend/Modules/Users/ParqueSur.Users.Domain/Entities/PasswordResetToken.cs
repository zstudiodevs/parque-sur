namespace ParqueSur.Users.Domain.Entities;

/// <summary>
/// Enlace para elegir una contraseña nueva ("¿Olvidaste tu contraseña?"). Solo se guarda el hash del token que viaja
/// por email; vence a la hora y se usa una sola vez.
/// </summary>
internal class PasswordResetToken
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? UsedAt { get; private set; }

    public bool IsUsed => UsedAt is not null;
    public bool IsUsableAt(DateTime now) => !IsUsed && ExpiresAt > now;

    private PasswordResetToken() { }

    public static PasswordResetToken Create(Guid userId, string tokenHash, DateTime expiresAt) => new()
    {
        UserId = userId,
        TokenHash = tokenHash,
        ExpiresAt = expiresAt,
    };

    public void MarkUsed(DateTime now)
    {
        UsedAt ??= now;
    }
}
