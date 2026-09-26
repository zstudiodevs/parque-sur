namespace ParqueSur.Users.Contracts.Authorization;

/// <summary>Roles de autorización (Identity). Viajan en el claim <see cref="ClaimType"/> del access token.</summary>
public static class Roles
{
    public const string ClaimType = "role";

    public const string Admin = "Admin";

    public static readonly IReadOnlyList<string> All = [Admin];
}
