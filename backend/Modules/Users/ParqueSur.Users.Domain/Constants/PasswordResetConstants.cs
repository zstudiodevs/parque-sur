namespace ParqueSur.Users.Domain.Constants;

internal static class PasswordResetConstants
{
    // SHA-256 en hexadecimal
    public const int TokenHashLength = 64;

    /// <summary>Entre dos pedidos del mismo usuario (el segundo, antes, no manda otro email).</summary>
    public static readonly TimeSpan MinInterval = TimeSpan.FromMinutes(2);
}
