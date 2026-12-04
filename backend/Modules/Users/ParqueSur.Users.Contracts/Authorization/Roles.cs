namespace ParqueSur.Users.Contracts.Authorization;

/// <summary>Roles de autorización (Identity). Viajan en el claim <see cref="ClaimType"/> del access token.</summary>
public static class Roles
{
    public const string ClaimType = "role";

    /// <summary>Todo: además de lo de la Secretaría, el personal (dar y quitar roles) y los partidos y entrenamientos de cualquier categoría.</summary>
    public const string Admin = "Admin";

    /// <summary>La oficina del club: afiliaciones, inscripciones, cuotas y pagos, entrenadores, planes, deportes y el panel.</summary>
    public const string Secretary = "Secretary";

    public static readonly IReadOnlyList<string> All = [Admin, Secretary];
}
