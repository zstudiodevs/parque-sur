using ParqueSur.Shared.Enums;

namespace ParqueSur.Members.Contracts.Dtos;

/// <summary>
/// Lo que las reglas de inscripción necesitan saber de una categoría (viene de Sports: el servicio lo arma con
/// ISportsCatalog). Las edades son edades deportivas (edad al 31/12); null = sin límite.
/// </summary>
/// <param name="IsAvailable">La categoría y su deporte están activos.</param>
public record EnrollmentCategoryDto(
    Guid CategoryId,
    Guid SportId,
    CategoryGender Gender,
    int? MinAge,
    int? MaxAge,
    bool IsAvailable);
