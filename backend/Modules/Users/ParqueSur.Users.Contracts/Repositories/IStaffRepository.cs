using ParqueSur.Users.Contracts.Dtos;

namespace ParqueSur.Users.Contracts.Repositories;

/// <summary>Personal del club: los usuarios con roles de Identity y su asignación.</summary>
public interface IStaffRepository
{
    /// <summary>Usuarios no borrados con algún rol, por apellido y nombre.</summary>
    Task<IReadOnlyList<StaffMemberDto>> GetStaff(CancellationToken cancellationToken);

    Task<StaffMemberDto> AssignRole(string email, string role, CancellationToken cancellationToken);

    /// <summary>Quita el rol. <paramref name="actorUserId"/> no puede quitarse a sí mismo el rol Admin.</summary>
    Task RemoveRole(Guid actorUserId, Guid userId, string role, CancellationToken cancellationToken);
}
