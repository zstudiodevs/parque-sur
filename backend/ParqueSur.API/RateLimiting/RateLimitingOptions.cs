namespace ParqueSur.API.RateLimiting;

/// <summary>
/// Límite de pedidos por IP de los endpoints de acceso (sección <c>RateLimiting</c>). Los valores por defecto son
/// generosos: la oficina o un evento del club pueden compartir la misma IP (wifi del club).
/// </summary>
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    /// <summary>Con <c>false</c> no se limita nada (los tests de la API lo apagan).</summary>
    public bool Enabled { get; set; } = true;

    public RateLimitRule Login { get; set; } = new() { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) };
    public RateLimitRule Register { get; set; } = new() { PermitLimit = 20, Window = TimeSpan.FromHours(1) };
    public RateLimitRule ForgotPassword { get; set; } = new() { PermitLimit = 5, Window = TimeSpan.FromMinutes(15) };
}

/// <summary>Como mucho <see cref="PermitLimit"/> pedidos por IP en cada ventana fija de <see cref="Window"/>.</summary>
public sealed class RateLimitRule
{
    public int PermitLimit { get; set; }
    public TimeSpan Window { get; set; }
}
