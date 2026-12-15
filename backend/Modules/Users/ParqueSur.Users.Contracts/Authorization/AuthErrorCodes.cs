namespace ParqueSur.Users.Contracts.Authorization;

/// <summary>Códigos de error del login que la API traduce a un status propio (extensión <c>code</c>).</summary>
public static class AuthErrorCodes
{
    /// <summary>Cuenta bloqueada por contraseñas incorrectas: 429.</summary>
    public const string AccountLockedOut = "AccountLockedOut";
}
