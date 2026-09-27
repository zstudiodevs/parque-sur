using ParqueSur.Shared.Enums;

namespace ParqueSur.Sports.Contracts.Catalog;

/// <summary>
/// Lectura del catálogo deportivo para otros módulos (p. ej. Members, para validar inscripciones y calcular cuotas).
/// Las escrituras siguen pasando por ISportsService.
/// </summary>
public interface ISportsCatalog
{
    /// <summary>Categorías por Id (incluidas las inactivas: <see cref="CategoryInfoDto.IsAvailable"/> lo indica).</summary>
    Task<IReadOnlyList<CategoryInfoDto>> GetCategories(IEnumerable<Guid> categoryIds, CancellationToken cancellationToken);

    /// <summary>Nombre y arancel vigente hoy de cada deporte pedido (los que no existen no aparecen).</summary>
    Task<IReadOnlyList<SportInfoDto>> GetSports(IEnumerable<Guid> sportIds, CancellationToken cancellationToken);

    /// <summary>
    /// Todos los deportes (por nombre) con todas sus categorías (por género, edad mínima y nombre), incluidos los
    /// inactivos: cada uno indica si está activo.
    /// </summary>
    Task<IReadOnlyList<SportCatalogDto>> GetAllSports(CancellationToken cancellationToken);
}

public record SportCatalogDto(Guid Id, string Name, bool IsActive, IReadOnlyList<CategoryCatalogDto> Categories);

public record CategoryCatalogDto(Guid Id, string Name, CategoryGender Gender, int? MinAge, int? MaxAge, bool IsActive);

/// <param name="IsAvailable">La categoría y su deporte están activos: se puede inscribir en ella.</param>
public record CategoryInfoDto(
    Guid Id,
    Guid SportId,
    string SportName,
    string Name,
    CategoryGender Gender,
    int? MinAge,
    int? MaxAge,
    bool IsAvailable);

/// <param name="CurrentFee">Arancel mensual vigente hoy, o null si no tiene.</param>
public record SportInfoDto(
    Guid Id,
    string Name,
    bool IsActive,
    decimal? CurrentFee);
