namespace ParqueSur.Shared.Infrastructure.Persistence;

/// <summary>
/// Patrones para <c>EF.Functions.ILike</c> (búsquedas sin distinguir mayúsculas: PostgreSQL sí las distingue al
/// comparar). El texto se escapa para que <c>%</c>, <c>_</c> y <c>\</c> se busquen literalmente.
/// </summary>
public static class Like
{
    /// <summary><c>%texto%</c>: el texto en cualquier parte.</summary>
    public static string Contains(string text) => $"%{Escape(text)}%";

    // \ es el carácter de escape por defecto de LIKE/ILIKE en PostgreSQL
    private static string Escape(string text) =>
        text.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
