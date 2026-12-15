using ParqueSur.Shared.Enums;

namespace ParqueSur.Users.Contracts.Directory;

/// <summary>
/// Lectura de datos de usuarios para otros módulos (p. ej. Members). Solo devuelve usuarios no borrados.
/// Las escrituras siguen pasando por los repositorios de Users.
/// </summary>
public interface IUserDirectory
{
    Task<UserSummaryDto?> FindByEmail(string email, CancellationToken cancellationToken);
    Task<UserSummaryDto?> GetById(Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<UserSummaryDto>> GetByIds(IEnumerable<Guid> userIds, CancellationToken cancellationToken);

    /// <summary>Ids de los usuarios cuyo nombre, apellido o email contienen el texto (como mucho <paramref name="limit"/>).</summary>
    Task<IReadOnlyList<Guid>> SearchIds(string text, int limit, CancellationToken cancellationToken);

    /// <summary>Ids de todos los usuarios de ese género (p. ej. para filtrar afiliaciones por género).</summary>
    Task<IReadOnlyList<Guid>> IdsByGender(Gender gender, CancellationToken cancellationToken);
}

/// <param name="PhoneNumber">Teléfono en formato E.164 (p. ej. para que un entrenador contacte a la familia de un jugador).</param>
/// <param name="WhatsAppConsent">Aceptó recibir avisos por WhatsApp.</param>
public record UserSummaryDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    DateOnly BirthDate,
    Gender Gender,
    string? PhoneNumber = null,
    bool WhatsAppConsent = false);
