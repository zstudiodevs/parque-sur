using System.Globalization;
using System.Text;
using ParqueSur.Billing.Contracts.Dtos;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;

namespace ParqueSur.API.Export;

/// <summary>Las columnas de cada listado que se exporta a Excel, con las etiquetas en español que usa la app.</summary>
public static class ClubExports
{
    public static readonly IReadOnlyList<ExcelColumn<MembershipExportRow>> Memberships =
    [
        new("N.º de socio", r => r.Holder.MemberNumber, ExcelFormat.Number),
        new("Titular", r => Name(r.Holder.FullName)),
        new("Email", r => r.Holder.Email),
        new("Teléfono", r => r.Holder.PhoneNumber),
        new("Plan", r => r.PlanIsBonified ? $"{r.PlanName} (bonificado)" : r.PlanName),
        new("Tipo", r => PlanKindLabel(r.PlanKind)),
        new("Estado", r => MembershipStatusLabel(r.Status)),
        new("Integrantes", r => string.Join(", ", r.Members.Select(m => Name(m.FullName)))),
        new("Miembros", r => r.MemberCount, ExcelFormat.Number),
        new("Miembros pendientes", r => r.PendingMemberCount, ExcelFormat.Number),
        new("Inscripciones pendientes", r => r.PendingEnrollmentCount, ExcelFormat.Number),
        new("Solicitada", r => DateOnly.FromDateTime(r.RequestedAt), ExcelFormat.Date),
    ];

    public static readonly IReadOnlyList<ExcelColumn<EnrollmentSummaryDto>> Enrollments =
    [
        new("N.º de socio", r => r.MemberNumber, ExcelFormat.Number),
        new("Socio", r => Name(r.MemberName)),
        new("Deporte", r => r.SportName),
        new("Categoría", r => r.CategoryName),
        new("Estado", r => EnrollmentStatusLabel(r.Status)),
        new("Bonificada", r => r.IsBonified),
        new("Solicitada", r => DateOnly.FromDateTime(r.RequestedAt), ExcelFormat.Date),
    ];

    public static readonly IReadOnlyList<ExcelColumn<DebtorDto>> Debtors =
    [
        new("Titular", r => Name(r.HolderName)),
        new("Email", r => r.HolderEmail),
        new("Teléfono", r => r.HolderPhoneNumber),
        new("Cuotas vencidas", r => r.OverdueCount, ExcelFormat.Number),
        new("Deuda vencida", r => r.OverdueAmount, ExcelFormat.Money),
        new("Vencimiento más viejo", r => r.OldestDueDate, ExcelFormat.Date),
        new("Total pendiente", r => r.PendingCharges.Sum(c => c.Balance), ExcelFormat.Money),
        new("Meses adeudados", r => string.Join(", ", r.PendingCharges.Select(c => c.Month))),
    ];

    public static readonly IReadOnlyList<ExcelColumn<RosterPlayerDto>> Roster =
    [
        new("N.º de socio", r => r.MemberNumber, ExcelFormat.Number),
        new("Apellido", r => r.LastName),
        new("Nombre", r => r.FirstName),
        new("Nacimiento", r => r.BirthDate, ExcelFormat.Date),
        new("Edad deportiva", r => r.SportAge, ExcelFormat.Number),
        new("Estado", r => r.Status == EnrollmentStatus.Active ? "Activo" : "Pendiente"),
        new("Con cuenta", r => r.HasAccount),
        new("Email", r => r.Email),
        new("Teléfono", r => r.PhoneNumber),
        new("Titular", r => r.Guardian is null ? null : $"{r.Guardian.FirstName} {r.Guardian.LastName}"),
        new("Email del titular", r => r.Guardian?.Email),
        new("Teléfono del titular", r => r.Guardian?.PhoneNumber),
    ];

    /// <summary>
    /// El mismo criterio que el buscador del plantel (<c>matchesPlayer</c> del frontend): cada palabra tiene que
    /// aparecer en el nombre, el apellido o el número de socio, sin distinguir mayúsculas ni tildes.
    /// </summary>
    public static bool MatchesPlayer(RosterPlayerDto player, string? query)
    {
        var terms = Normalize(query ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var haystack = Normalize($"{player.FirstName} {player.LastName} {player.MemberNumber}");
        return terms.All(haystack.Contains);
    }

    private static string Normalize(string text)
    {
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                builder.Append(char.IsWhiteSpace(c) ? ' ' : char.ToLowerInvariant(c));
        }
        return builder.ToString();
    }

    /// <summary>Las cuentas borradas llegan sin nombre (como en la app).</summary>
    private static string Name(string name) => string.IsNullOrWhiteSpace(name) ? "Usuario eliminado" : name;

    private static string PlanKindLabel(PlanKind kind) => kind switch
    {
        PlanKind.Individual => "Individual",
        PlanKind.Family => "Grupo familiar",
        _ => kind.ToString(),
    };

    private static string MembershipStatusLabel(MembershipStatus status) => status switch
    {
        MembershipStatus.Pending => "Pendiente",
        MembershipStatus.Active => "Activa",
        MembershipStatus.Suspended => "Suspendida",
        MembershipStatus.Rejected => "Rechazada",
        MembershipStatus.Withdrawn => "Retirada",
        MembershipStatus.Cancelled => "Cancelada",
        _ => status.ToString(),
    };

    private static string EnrollmentStatusLabel(EnrollmentStatus status) => status switch
    {
        EnrollmentStatus.Pending => "Pendiente",
        EnrollmentStatus.Active => "Inscripto",
        EnrollmentStatus.Rejected => "Rechazada",
        EnrollmentStatus.Ended => "Baja",
        EnrollmentStatus.Suspended => "Suspendida",
        _ => status.ToString(),
    };
}
