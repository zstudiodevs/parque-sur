using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace ParqueSur.Shared.Infrastructure.Persistence;

/// <summary>Configuración común de PostgreSQL para los DbContext de los módulos.</summary>
public static class PostgresExtensions
{
    public const string MigrationsHistoryTable = "__EFMigrationsHistory";
    private const int MaxRetryCount = 3;
    private static readonly TimeSpan MaxRetryDelay = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Extensión y tipo de texto que no distingue mayúsculas (igualdad e índices únicos), para los nombres que deben ser
    /// únicos sin importar cómo se escriban ("Hockey" y "hockey"). Es "trusted": la crea el dueño de la base.
    /// </summary>
    public const string CaseInsensitiveText = "citext";

    /// <summary>Texto sin distinguir mayúsculas (<see cref="CaseInsensitiveText"/>); el largo lo valida el dominio.</summary>
    public static PropertyBuilder<string> IsCaseInsensitive(this PropertyBuilder<string> property) =>
        property.HasColumnType(CaseInsensitiveText);

    /// <summary>
    /// PostgreSQL con el historial de migraciones en el schema del módulo, reintentos ante fallos transitorios (la base
    /// puede estar en otra red) y la auditoría de <see cref="AuditTimestampsInterceptor"/>.
    /// </summary>
    public static DbContextOptionsBuilder UsePostgres(
        this DbContextOptionsBuilder options, string connectionString, string schema, IServiceProvider services) =>
        options
            .UseNpgsql(WithoutGssEncryption(connectionString), npgsql => npgsql
                .MigrationsHistoryTable(MigrationsHistoryTable, schema)
                // Pocos reintentos y cortos: un corte breve se recupera, una base caída falla rápido
                .EnableRetryOnFailure(MaxRetryCount, MaxRetryDelay, errorCodesToAdd: null))
            .AddInterceptors(services.GetRequiredService<AuditTimestampsInterceptor>());

    /// <summary>
    /// Sin cifrado GSS (Kerberos), salvo que la connection string diga otra cosa: no lo usamos (usuario y contraseña con
    /// SSL; el pooler de Supabase no lo admite) y, por defecto, Npgsql lo intenta en cada conexión nueva, lo que en las
    /// imágenes de .NET sin <c>libgssapi_krb5</c> deja "Cannot load library" en la consola.
    /// </summary>
    internal static string WithoutGssEncryption(string connectionString)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        if (!connectionString.Contains("GSS", StringComparison.OrdinalIgnoreCase))
            builder.GssEncryptionMode = GssEncryptionMode.Disable;
        return builder.ConnectionString;
    }

    /// <summary>El guardado chocó con un índice único (clave duplicada).</summary>
    public static bool IsUniqueViolation(this DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
