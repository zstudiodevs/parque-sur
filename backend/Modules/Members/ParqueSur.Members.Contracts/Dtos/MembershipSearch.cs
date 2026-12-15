using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Enums;

namespace ParqueSur.Members.Contracts.Dtos;

/// <summary>Filtros del listado de afiliaciones de la administración (también los de su exportación a Excel).</summary>
/// <param name="PendingMembers">Solo las que tienen algún miembro pendiente de aprobación.</param>
/// <param name="Search">Texto a buscar en el nombre o email de los socios.</param>
/// <param name="Gender">Solo las que tienen algún miembro (no quitado ni rechazado) de ese género.</param>
/// <param name="PlanId">Solo las de ese plan.</param>
public record MembershipSearchFilter(
    MembershipStatus? Status = null,
    bool PendingMembers = false,
    string? Search = null,
    Gender? Gender = null,
    Guid? PlanId = null);

/// <summary>Lo que los filtros necesitan de Users (lo resuelve el servicio con <c>IUserDirectory</c>).</summary>
/// <param name="SearchUserIds">Usuarios cuyo nombre o email coincide con la búsqueda.</param>
/// <param name="GenderUserIds">Usuarios del género del filtro (los menores sin cuenta tienen el género en Members).</param>
public record MembershipUserFilter(
    IReadOnlyCollection<Guid>? SearchUserIds = null,
    IReadOnlyCollection<Guid>? GenderUserIds = null);

/// <summary>Una afiliación en la exportación a Excel (los datos de las cuentas los completa el servicio desde Users).</summary>
/// <param name="Members">Los miembros no quitados ni rechazados, el titular primero.</param>
/// <param name="MemberCount">Miembros vivos (pendientes y activos), como en el listado.</param>
public record MembershipExportRow(
    Guid Id,
    MembershipStatus Status,
    string PlanName,
    PlanKind PlanKind,
    bool PlanIsBonified,
    IReadOnlyList<MembershipExportMember> Members,
    int MemberCount,
    int PendingMemberCount,
    int PendingEnrollmentCount,
    DateTime RequestedAt)
{
    public MembershipExportMember Holder => Members.First(m => m.IsHolder);
}

/// <param name="FirstName">De la cuenta (lo completa el servicio) o del menor sin cuenta.</param>
public record MembershipExportMember(
    Guid? UserId,
    long? MemberNumber,
    bool IsHolder,
    MemberStatus Status,
    string FirstName,
    string LastName,
    string? Email = null,
    string? PhoneNumber = null)
{
    public string FullName => $"{FirstName} {LastName}".Trim();
}
