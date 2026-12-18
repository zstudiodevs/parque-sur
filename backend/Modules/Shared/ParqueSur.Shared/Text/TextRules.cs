using System.Text.RegularExpressions;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Shared.Text;

/// <summary>
/// Qué se acepta en los textos que escriben los usuarios. Todo lo que se guarda puede terminar en un aviso (la app, un
/// email, WhatsApp) que el club le manda a otra persona: un nombre con HTML o con una dirección web convertiría ese
/// aviso en phishing. Las salidas igual escapan lo suyo (Angular, <c>EmailTemplates</c>); esto evita que se guarde y
/// cubre lo que escapar no resuelve: los clientes de correo y WhatsApp convierten en enlace un "sitio.com" en texto
/// plano. Se aplica sobre el valor ya normalizado por <see cref="TextNormalizer"/>. Espejo en el frontend:
/// <c>utils/safe-text.ts</c>.
/// </summary>
public static partial class TextRules
{
    /// <summary>Nombre o apellido: letras de cualquier idioma, espacios, apóstrofo, guion y punto (de abreviatura: "Ma. Laura").</summary>
    public static bool IsPersonName(string value) => PersonName().IsMatch(value) && !HasLink(value);

    /// <summary>Calle, ciudad o departamento: lo de los nombres más números y la puntuación de las direcciones ("1° B", "e/ 3 y 4").</summary>
    public static bool IsPlace(string value) => Place().IsMatch(value) && !HasLink(value);

    /// <summary>Etiquetas HTML (o su comienzo): "&lt;a", "&lt;/p", "&lt;!--". "menos de &lt; 15" no lo es.</summary>
    public static bool HasMarkup(string value) => Markup().IsMatch(value);

    /// <summary>Algo que un cliente de correo o WhatsApp convierte en enlace: "https://…", "www.…", "sitio.com", "a@b.com".</summary>
    public static bool HasLink(string value) => Link().IsMatch(value);

    /// <summary>
    /// Título corto que carga el club (deporte, categoría, plan, rival, evento): limpio y en una línea, sin HTML ni
    /// enlaces. Vacío si no hay texto: los largos los valida cada entidad.
    /// </summary>
    public static string Label(string? value)
    {
        var text = TextNormalizer.Clean(value);
        EnsureNoMarkup(text);
        if (HasLink(text))
            throw new LinkNotAllowedException(text);
        return text;
    }

    /// <summary>
    /// Texto libre (motivos, notas, lugares, descripciones): limpio y sin HTML, conserva los saltos de línea. Admite
    /// enlaces (p. ej. el mapa de la cancha): lo escribe quien gestiona, no cualquiera que se registre.
    /// </summary>
    public static string FreeText(string? value)
    {
        var text = TextNormalizer.CleanMultiline(value);
        EnsureNoMarkup(text);
        return text;
    }

    private static void EnsureNoMarkup(string text)
    {
        if (HasMarkup(text))
            throw new MarkupNotAllowedException(text);
    }

    [GeneratedRegex(@"^[\p{L}\p{M} .'’-]+$")]
    private static partial Regex PersonName();

    [GeneratedRegex(@"^[\p{L}\p{M}0-9 .,;'’/°ºª()#&+-]+$")]
    private static partial Regex Place();

    [GeneratedRegex(@"<[A-Za-z/!?]")]
    private static partial Regex Markup();

    // Un dominio: algo, punto y una extensión de 2 letras o más pegada ("sitio.com"); "C.A.S.I." o "Av. Mitre" no lo son.
    // Con {2} alcanza para encontrarlo y el costo es lineal ({2,} sería cuadrático con un texto muy largo sin puntos).
    [GeneratedRegex(@"://|\bwww\.|[\p{L}\p{N}_-]{2}\.\p{L}{2}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Link();
}
