namespace ParqueSur.Users.Domain.Constants;

/// <summary>Bloqueo de la cuenta por contraseñas incorrectas (lockout de Identity).</summary>
internal static class LockoutConstants
{
    /// <summary>Intentos fallidos seguidos que bloquean la cuenta.</summary>
    public const int MaxFailedAttempts = 5;

    /// <summary>Cuánto dura el bloqueo.</summary>
    public static readonly TimeSpan Duration = TimeSpan.FromMinutes(15);
}
