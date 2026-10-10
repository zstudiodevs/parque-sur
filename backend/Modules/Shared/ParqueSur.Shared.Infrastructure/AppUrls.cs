namespace ParqueSur.Shared.Infrastructure;

/// <summary>
/// Dirección pública del frontend (<see cref="FrontendUrlKey"/>), para armar los enlaces que salen de la API (emails de
/// notificaciones, recuperación de contraseña).
/// </summary>
public sealed class AppUrls(string frontendUrl)
{
    public const string FrontendUrlKey = "App:FrontendUrl";
    public const string DefaultFrontendUrl = "http://localhost:4200";

    public string FrontendUrl { get; } = frontendUrl.TrimEnd('/');

    /// <summary>Enlace absoluto a una ruta del frontend ("/membership" → "https://club…/membership").</summary>
    public string Link(string path) => $"{FrontendUrl}/{path.TrimStart('/')}";
}
