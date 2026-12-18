using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Shared.Text;

/// <summary>
/// Normaliza los textos que escriben los usuarios (nombres, calles, ciudades) para que se guarden con una
/// sola forma: Unicode NFC (la "á" compuesta), sin caracteres de control, sin espacios de más y con las
/// mayúsculas en su lugar. Las tildes que faltan no se pueden adivinar: se conservan las que vinieron.
/// </summary>
public static partial class TextNormalizer
{
    /// <summary>Partículas que van en minúscula salvo al principio ("María del Carmen de la Fuente").</summary>
    private static readonly HashSet<string> Particles = new(StringComparer.Ordinal)
    {
        "de", "del", "la", "las", "los", "y", "e", "da", "das", "di", "do", "dos", "du", "van", "von", "der",
    };

    /// <summary>En calles y ciudades también "al" ("Camino al Puerto").</summary>
    private static readonly HashSet<string> PlaceParticles = new(Particles, StringComparer.Ordinal) { "al" };

    /// <summary>
    /// Tope de lo que se procesa, muy por encima del campo más largo (1000): componer los acentos de un texto enorme
    /// preparado a propósito consume CPU en proporción al cuadrado del largo, y el registro es anónimo. El largo de
    /// cada campo lo valida su entidad.
    /// </summary>
    public const int MaxInputLength = 5000;

    /// <summary>
    /// Recorta, colapsa los espacios, saca los caracteres de control y los invisibles (espacios de ancho cero, marcas
    /// que invierten el sentido del texto: sirven para disfrazar lo que se lee) y compone los acentos (NFC).
    /// </summary>
    public static string Clean(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;

        EnsureProcessable(value);
        var composed = value.Normalize(NormalizationForm.FormC);
        var builder = new StringBuilder(composed.Length);
        foreach (var c in composed)
        {
            if (char.IsControl(c))
                builder.Append(' ');
            else if (!IsInvisible(c))
                builder.Append(c);
        }
        return Whitespace().Replace(builder.ToString(), " ").Trim();
    }

    /// <summary>Como <see cref="Clean"/>, pero conserva los saltos de línea (como mucho uno en blanco entre párrafos).</summary>
    public static string CleanMultiline(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;

        EnsureProcessable(value);
        var lines = value.ReplaceLineEndings("\n").Split('\n').Select(Clean);
        return BlankLines().Replace(string.Join('\n', lines), "\n\n").Trim();
    }

    private static void EnsureProcessable(string value)
    {
        if (value.Length > MaxInputLength)
            throw new TextTooLongException(value.Length);
    }

    private static bool IsInvisible(char c) => char.GetUnicodeCategory(c) == UnicodeCategory.Format;

    /// <summary>Nombre o apellido: "MARIA DEL carmen" → "Maria del Carmen", "garcía-lópez" → "García-López".</summary>
    public static string PersonName(string? value) => Words(value, Particles, romanNumerals: false);

    /// <summary>Calle o ciudad: como los nombres, y respeta los números ("9 de julio" → "9 de Julio", "pio xii" → "Pio XII").</summary>
    public static string PlaceName(string? value) => Words(value, PlaceParticles, romanNumerals: true);

    /// <summary>Número de calle: sin espacios ni ceros a la izquierda; "s/n" → "S/N".</summary>
    public static string StreetNumber(string? value)
    {
        var text = Clean(value).Replace(" ", string.Empty, StringComparison.Ordinal).ToUpperInvariant();
        if (text is "SN" or "S/N" or "S/NRO" or "S/NÚMERO" or "S/NUMERO") return "S/N";
        if (text.Length > 0 && text.All(char.IsAsciiDigit))
        {
            var trimmed = text.TrimStart('0');
            return trimmed.Length == 0 ? "0" : trimmed;
        }
        return text;
    }

    /// <summary>Piso y departamento: los códigos cortos en mayúscula ("4b" → "4B", "pb" → "PB", "piso 2 dpto a" → "Piso 2 Dpto A").</summary>
    public static string Unit(string? value)
    {
        var words = Clean(value).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', words.Select(word =>
            word.Any(char.IsDigit) || word.Count(char.IsLetter) <= 2
                ? word.ToUpperInvariant()
                : Capitalize(word)));
    }

    /// <summary>
    /// Además de las mayúsculas, unifica el apóstrofo ("D´Angelo") y separa lo que sigue a un punto ("Av.Mitre" →
    /// "Av. Mitre"): así tampoco queda nada con forma de dirección web.
    /// </summary>
    private static string Words(string? value, HashSet<string> particles, bool romanNumerals)
    {
        var text = DotBeforeLetter().Replace(Apostrophes().Replace(Clean(value), "'"), ". ");
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < words.Length; i++)
        {
            var word = words[i];
            var lower = word.ToLowerInvariant();
            if (word.Any(char.IsDigit))
                continue;
            if (i > 0 && particles.Contains(lower))
                words[i] = lower;
            else if (romanNumerals && i > 0 && RomanNumeral().IsMatch(lower))
                words[i] = word.ToUpperInvariant();
            else
                words[i] = CapitalizeParts(word);
        }
        return string.Join(' ', words);
    }

    /// <summary>Mayúscula inicial también después de guion o apóstrofo ("o'connor" → "O'Connor").</summary>
    private static string CapitalizeParts(string word)
    {
        var builder = new StringBuilder(word.Length);
        var start = true;
        foreach (var c in word)
        {
            builder.Append(start ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c));
            start = c is '-' or '\'' or '’';
        }
        return builder.ToString();
    }

    private static string Capitalize(string word) =>
        word.Length == 0 ? word : char.ToUpperInvariant(word[0]) + word[1..].ToLowerInvariant();

    [GeneratedRegex("[´`‘ʼ]")]
    private static partial Regex Apostrophes();

    [GeneratedRegex(@"\.(?=\p{L})")]
    private static partial Regex DotBeforeLetter();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex BlankLines();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    /// <summary>I a XXXIX: "Juan XXIII", "Pío XII".</summary>
    [GeneratedRegex("^x{0,3}(ix|iv|v?i{0,3})$")]
    private static partial Regex RomanNumeral();
}
