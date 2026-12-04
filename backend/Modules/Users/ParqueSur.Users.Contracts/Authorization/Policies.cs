namespace ParqueSur.Users.Contracts.Authorization;

/// <summary>Políticas de autorización de la API (se registran en <c>Program.cs</c>).</summary>
public static class Policies
{
    /// <summary>Personal de administración del club: <see cref="Roles.Admin"/> o <see cref="Roles.Secretary"/>.</summary>
    public const string Staff = "Staff";

    /// <summary>Los roles que cumplen <see cref="Staff"/>.</summary>
    public static readonly IReadOnlyList<string> StaffRoles = [Roles.Admin, Roles.Secretary];
}
