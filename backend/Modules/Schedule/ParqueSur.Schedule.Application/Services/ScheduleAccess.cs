using ParqueSur.Members.Contracts.Directory;
using ParqueSur.Sports.Contracts.Catalog;

namespace ParqueSur.Schedule.Application.Services;

/// <summary>
/// Quién gestiona (partidos y entrenamientos) una categoría: un Admin, quien la entrena hoy o quien integra hoy la
/// subcomisión de su deporte. Entrenadores y subcomisiones los sabe Members; a qué deporte pertenece cada categoría,
/// Sports.
/// </summary>
internal class ScheduleAccess(IMembersDirectory membersDirectory, ISportsCatalog sportsCatalog)
{
    public async Task<bool> CanManage(Guid userId, bool isAdmin, Guid categoryId, CancellationToken cancellationToken)
    {
        if (isAdmin || await membersDirectory.GetCurrentCoachRole(userId, categoryId, cancellationToken) is not null)
            return true;

        var committeeSportIds = await membersDirectory.GetCurrentCommitteeSportIds(userId, cancellationToken);
        if (committeeSportIds.Count == 0)
            return false;
        var category = (await sportsCatalog.GetCategories([categoryId], cancellationToken)).SingleOrDefault();
        return category is not null && committeeSportIds.Contains(category.SportId);
    }

    /// <summary>
    /// Categorías que el usuario gestiona hoy (sin contar el rol Admin): las que entrena y todas las de los deportes de
    /// su subcomisión, también las inactivas (pueden tener partidos y horarios cargados).
    /// </summary>
    public async Task<IReadOnlySet<Guid>> ManagedCategoryIds(Guid userId, CancellationToken cancellationToken)
    {
        var result = (await membersDirectory.GetCurrentCoachCategoryIds(userId, cancellationToken)).ToHashSet();
        var committeeSportIds = await membersDirectory.GetCurrentCommitteeSportIds(userId, cancellationToken);
        if (committeeSportIds.Count > 0)
        {
            var sports = await sportsCatalog.GetAllSports(cancellationToken);
            result.UnionWith(sports
                .Where(s => committeeSportIds.Contains(s.Id))
                .SelectMany(s => s.Categories)
                .Select(c => c.Id));
        }
        return result;
    }
}
