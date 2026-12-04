using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Enums;

namespace ParqueSur.Members.Contracts.Directory;

/// <summary>
/// Lectura de socios, grupos familiares y entrenadores para otros módulos (p. ej. Schedule, para las citaciones).
/// Los datos personales de los socios con cuenta viven en Users: aquí solo sus Ids.
/// </summary>
public interface IMembersDirectory
{
    /// <summary>Rol con que el usuario entrena hoy la categoría (siendo socio activo), o null si no la entrena.</summary>
    Task<CoachRole?> GetCurrentCoachRole(Guid userId, Guid categoryId, CancellationToken cancellationToken);

    /// <summary>Categorías que el usuario entrena hoy.</summary>
    Task<IReadOnlyList<Guid>> GetCurrentCoachCategoryIds(Guid userId, CancellationToken cancellationToken);

    /// <summary>Deportes cuya subcomisión integra hoy el usuario (siempre que siga siendo socio activo).</summary>
    Task<IReadOnlyList<Guid>> GetCurrentCommitteeSportIds(Guid userId, CancellationToken cancellationToken);

    /// <summary>Miembros con inscripción activa en la categoría (los que se pueden citar).</summary>
    Task<IReadOnlyList<Guid>> GetActivePlayerMemberIds(Guid categoryId, CancellationToken cancellationToken);

    /// <summary>
    /// Miembros por los que el usuario responde: él mismo (si es miembro vivo) y, si es titular de una afiliación viva,
    /// todos los miembros vivos de su grupo.
    /// </summary>
    Task<IReadOnlyList<Guid>> GetManagedMemberIds(Guid userId, CancellationToken cancellationToken);

    /// <summary>Inscripciones activas de esos miembros: en qué categoría juega cada uno.</summary>
    Task<IReadOnlyList<MemberCategoryDto>> GetActiveCategories(IEnumerable<Guid> memberIds, CancellationToken cancellationToken);

    /// <summary>Miembros por Id (cualquier estado), con su cuenta y el titular de su afiliación.</summary>
    Task<IReadOnlyList<MemberInfoDto>> GetMembers(IEnumerable<Guid> memberIds, CancellationToken cancellationToken);
}

/// <summary>Un miembro juega (inscripción activa) en una categoría.</summary>
public record MemberCategoryDto(Guid MemberId, Guid CategoryId);

/// <summary>
/// Un miembro: con cuenta (<paramref name="UserId"/>; nombre en Users) o menor sin cuenta (nombre y datos propios).
/// </summary>
public record MemberInfoDto(
    Guid MemberId,
    Guid? UserId,
    Guid? HolderUserId,
    string? FirstName,
    string? LastName,
    DateOnly? BirthDate,
    Gender? Gender);
