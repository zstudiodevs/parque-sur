namespace ParqueSur.Shared.Pagination;

/// <summary>Una página de resultados. <paramref name="Page"/> empieza en 1.</summary>
public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Total,
    int Page,
    int PageSize);
