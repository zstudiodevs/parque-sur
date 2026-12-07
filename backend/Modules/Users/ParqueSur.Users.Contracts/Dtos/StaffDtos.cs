namespace ParqueSur.Users.Contracts.Dtos;

/// <summary>Un usuario con algún rol de <see cref="Authorization.Roles.All"/>.</summary>
public record StaffMemberDto(
    Guid UserId,
    string FirstName,
    string LastName,
    string Email,
    IReadOnlyList<string> Roles);

/// <summary>Da un rol al usuario con ese email.</summary>
public record AssignStaffRoleRequest(string Email, string Role);
