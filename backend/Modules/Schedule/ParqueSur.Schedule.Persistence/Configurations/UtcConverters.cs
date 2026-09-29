using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ParqueSur.Schedule.Persistence.Configurations;

/// <summary>
/// Los instantes se guardan en UTC; al leerlos se marcan como tales para que viajen con "Z" y el navegador los muestre
/// en la hora local.
/// </summary>
internal static class UtcConverters
{
    public static readonly ValueConverter<DateTime, DateTime> Required =
        new(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    public static readonly ValueConverter<DateTime?, DateTime?> Optional =
        new(v => v, v => v == null ? v : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc));
}
