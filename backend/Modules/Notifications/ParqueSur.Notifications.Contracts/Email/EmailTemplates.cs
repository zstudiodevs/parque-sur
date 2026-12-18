using System.Net;
using ParqueSur.Shared.Text;

namespace ParqueSur.Notifications.Contracts.Email;

/// <summary>El formato de los emails del club: el texto, un botón con el enlace y el pie. Texto plano y HTML simple.</summary>
public static class EmailTemplates
{
    private const string ClubBlue = "#003398";

    /// <summary>
    /// "Hola, Juana:". Si el nombre guardado no es un nombre (una cuenta anterior a las reglas de <see cref="TextRules"/>),
    /// solo "Hola:": el email lo firma el club y cualquiera puede registrar una cuenta con el email de otro.
    /// </summary>
    public static string Greeting(string firstName) => TextRules.IsPersonName(firstName) ? $"Hola, {firstName}:" : "Hola:";

    /// <param name="paragraphs">Párrafos del cuerpo (texto plano; se escapan para el HTML).</param>
    /// <param name="action">Botón con su enlace (absoluto), si hay.</param>
    public static EmailMessage Build(string to, string subject, IReadOnlyList<string> paragraphs, (string Label, string Url)? action, string footer)
    {
        var text = string.Join("\n\n", paragraphs);
        if (action is { } a)
            text += $"\n\n{a.Label}: {a.Url}";
        text += $"\n\n—\n{footer}";

        var html = $"""
            <div style="font-family:Arial,Helvetica,sans-serif;max-width:560px;margin:0 auto;color:#1b1b1f">
              <p style="margin:0 0 24px;color:{ClubBlue};font-weight:700;letter-spacing:.08em;text-transform:uppercase;font-size:12px">Club Parque Sur</p>
              {string.Concat(paragraphs.Select(p => $"<p style=\"margin:0 0 16px;line-height:1.5\">{WebUtility.HtmlEncode(p)}</p>"))}
              {(action is { } b ? $"<p style=\"margin:24px 0\"><a href=\"{WebUtility.HtmlEncode(b.Url)}\" style=\"background:{ClubBlue};color:#ffffff;padding:12px 20px;border-radius:20px;text-decoration:none;display:inline-block\">{WebUtility.HtmlEncode(b.Label)}</a></p>" : string.Empty)}
              <p style="margin:32px 0 0;color:#5f5e5a;font-size:12px">{WebUtility.HtmlEncode(footer)}</p>
            </div>
            """;

        return new EmailMessage(to, TextNormalizer.Clean(subject), text, html);
    }
}
