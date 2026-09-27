namespace ParqueSur.Shared.Time;

/// <summary>
/// Reloj del club. Los instantes (auditoría, tokens, fechas de revisión) se manejan en UTC; las fechas del negocio
/// (vigencia de cuotas y aranceles, edades, avisos, asignaciones) son las del día en la zona horaria del club: entre
/// las 21:00 y las 00:00 de Argentina, en UTC ya es mañana. Se inyecta (con <see cref="TimeProvider"/> debajo) para que
/// los tests fijen la fecha.
/// </summary>
public sealed class ClubClock(TimeProvider timeProvider, TimeZoneInfo timeZone)
{
    public const string DefaultTimeZoneId = "America/Argentina/Buenos_Aires";

    public TimeZoneInfo TimeZone { get; } = timeZone;

    /// <summary>Ahora, en UTC (<see cref="DateTimeKind.Utc"/>).</summary>
    public DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>Hoy en el club.</summary>
    public DateOnly Today => DateOnly.FromDateTime(ToClubTime(UtcNow));

    /// <summary>Un instante UTC en la hora local del club (acepta <see cref="DateTimeKind.Unspecified"/>, como lo devuelve la BD).</summary>
    public DateTime ToClubTime(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), TimeZone);

    /// <summary>El instante UTC en que empieza (00:00 del club) el día <paramref name="date"/>.</summary>
    public DateTime StartOfDayUtc(DateOnly date) =>
        TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), TimeZone);

    /// <summary>Zona horaria por su Id IANA (<c>America/Argentina/Buenos_Aires</c>); en Windows se traduce vía ICU.</summary>
    public static TimeZoneInfo FindTimeZone(string? id) =>
        TimeZoneInfo.FindSystemTimeZoneById(string.IsNullOrWhiteSpace(id) ? DefaultTimeZoneId : id);
}
