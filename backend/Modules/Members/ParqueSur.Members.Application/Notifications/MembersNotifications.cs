using System.Globalization;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Publishing;

namespace ParqueSur.Members.Application.Notifications;

/// <summary>
/// Textos (en español, como los ve el socio) de las notificaciones de Members. Reciben la afiliación ya completada con
/// los datos de Users y Sports. A los menores sin cuenta los representa su titular.
/// </summary>
internal static class MembersNotifications
{
    public const string MembershipLink = "/membership";
    public const string CoachLink = "/coach";
    public const string CommitteeLink = "/committee";

    /// <summary>"Mi afiliación" lista para inscribirse: el próximo paso de quien se acaba de hacer socio.</summary>
    public const string EnrollLink = "/membership?inscribir=true";

    /// <summary>Lo que se le sugiere a quien se acaba de hacer socio (también va en el email).</summary>
    public const string EnrollHint = "Ahora puedes inscribirte a un deporte desde Mi afiliación.";

    /// <summary>Lo que además se manda por email: los cambios en la afiliación (el resto queda en la app).</summary>
    public static readonly IReadOnlySet<NotificationType> EmailTypes = new HashSet<NotificationType>
    {
        NotificationType.MembershipCreated,
        NotificationType.MembershipApproved,
        NotificationType.MembershipRejected,
        NotificationType.MembershipSuspended,
        NotificationType.MembershipReactivated,
        NotificationType.MembershipCancelled,
        NotificationType.MembershipPlanChanged,
        NotificationType.EnrollmentBonified,
        NotificationType.EnrollmentBonificationRemoved,
    };

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("es-AR");

    // --- Afiliaciones ------------------------------------------------------------------------------

    /// <summary>Alta en ventanilla: nace aprobada.</summary>
    public static IEnumerable<NewNotification> MembershipCreated(MembershipDto membership)
    {
        yield return Create(HolderUserId(membership), NotificationType.MembershipCreated,
            "Ya eres socio de Parque Sur",
            $"Tu afiliación al plan {membership.Plan.Name} está activa. {EnrollHint}",
            EnrollLink);
    }

    /// <summary>Al titular y a cada socio con cuenta que se aprobó junto con la afiliación.</summary>
    public static IEnumerable<NewNotification> MembershipApproved(MembershipDto before, MembershipDto after)
    {
        var holder = Holder(after);
        yield return Create(HolderUserId(after), NotificationType.MembershipApproved,
            "Tu afiliación fue aprobada",
            $"Ya eres socio de Parque Sur con el plan {after.Plan.Name}. {EnrollHint}",
            EnrollLink);

        var pendingBefore = before.Members.Where(m => m.Status == MemberStatus.Pending).Select(m => m.Id).ToHashSet();
        foreach (var member in after.Members.Where(m =>
                     !m.IsHolder && m.UserId is not null && m.Status == MemberStatus.Active && pendingBefore.Contains(m.Id)))
        {
            yield return Create(member.UserId!.Value, NotificationType.MemberApproved,
                "Ya eres socio de Parque Sur",
                $"Se aprobó la afiliación de {NameOf(holder)} y ya formas parte del grupo. {EnrollHint}",
                EnrollLink);
        }
    }

    public static IEnumerable<NewNotification> MembershipRejected(MembershipDto membership)
    {
        yield return ToHolder(membership, NotificationType.MembershipRejected,
            "Tu solicitud de afiliación fue rechazada",
            $"Motivo: {membership.RejectionReason}");
    }

    public static IEnumerable<NewNotification> MembershipSuspended(MembershipDto membership) =>
        ToGroup(membership, NotificationType.MembershipSuspended,
            "Tu afiliación está suspendida",
            $"La afiliación al plan {membership.Plan.Name} fue suspendida. Consulta con la administración del club.");

    public static IEnumerable<NewNotification> MembershipReactivated(MembershipDto membership) =>
        ToGroup(membership, NotificationType.MembershipReactivated,
            "Tu afiliación se reactivó",
            $"La afiliación al plan {membership.Plan.Name} vuelve a estar activa.");

    public static IEnumerable<NewNotification> MembershipCancelled(MembershipDto membership) =>
        ToGroup(membership, NotificationType.MembershipCancelled,
            "Tu afiliación fue dada de baja",
            $"La afiliación al plan {membership.Plan.Name} se canceló.");

    /// <summary>Al titular, que es quien paga. Si el plan no cambió, no hay aviso.</summary>
    public static IEnumerable<NewNotification> MembershipPlanChanged(MembershipDto before, MembershipDto after)
    {
        if (before.Plan.Id == after.Plan.Id)
            yield break;

        var bonified = after.Plan.IsBonified ? " (la cuota social está bonificada)" : string.Empty;
        yield return ToHolder(after, NotificationType.MembershipPlanChanged,
            "Cambió el plan de tu afiliación",
            $"Tu afiliación pasó al plan {after.Plan.Name}{bonified}. Cuota mensual: {Money(after.MonthlyTotal)}, " +
            "desde la próxima cuota.");
    }

    // --- Miembros ----------------------------------------------------------------------------------

    /// <summary>Al que se sumó (si tiene cuenta) y al titular.</summary>
    public static IEnumerable<NewNotification> MemberAdded(MembershipDto membership, MemberDto member)
    {
        var holder = Holder(membership);
        if (member.UserId is { } userId)
        {
            yield return member.Status == MemberStatus.Pending
                ? Create(userId, NotificationType.MemberAdded,
                    $"{NameOf(holder)} te sumó a su grupo",
                    "Tu incorporación a la afiliación está pendiente de aprobación del club.")
                : Create(userId, NotificationType.MemberAdded,
                    $"Te sumaron al grupo de {NameOf(holder)}",
                    "Ya formas parte de la afiliación.");
        }

        yield return ToHolder(membership, NotificationType.MemberAdded,
            $"Se sumó {NameOf(member)} a tu grupo",
            member.Status == MemberStatus.Pending
                ? $"{NameOf(member)} quedó pendiente de aprobación del club."
                : $"{NameOf(member)} ya forma parte de tu afiliación.");
    }

    public static IEnumerable<NewNotification> MemberApproved(MembershipDto membership, MemberDto member)
    {
        var holder = Holder(membership);
        if (member.UserId is { } userId)
        {
            yield return Create(userId, NotificationType.MemberApproved,
                "Ya formas parte del grupo",
                $"Se aprobó tu incorporación al grupo de {NameOf(holder)}. {EnrollHint}",
                EnrollLink);
        }

        yield return ToHolder(membership, NotificationType.MemberApproved,
            $"Se aprobó a {NameOf(member)}",
            $"{NameOf(member)} ya forma parte de tu grupo.");
    }

    public static IEnumerable<NewNotification> MemberRejected(MembershipDto membership, MemberDto member)
    {
        var holder = Holder(membership);
        if (member.UserId is { } userId)
        {
            yield return Create(userId, NotificationType.MemberRejected,
                "No se aprobó tu incorporación",
                $"La administración no aprobó tu incorporación al grupo de {NameOf(holder)}.");
        }

        yield return ToHolder(membership, NotificationType.MemberRejected,
            $"No se aprobó a {NameOf(member)}",
            $"La administración no aprobó la incorporación de {NameOf(member)} a tu grupo.");
    }

    public static IEnumerable<NewNotification> MemberRemoved(MembershipDto membership, MemberDto member)
    {
        var holder = Holder(membership);
        if (member.UserId is { } userId)
        {
            yield return Create(userId, NotificationType.MemberRemoved,
                $"Ya no formas parte del grupo de {NameOf(holder)}",
                "Se te dio de baja de la afiliación.");
        }

        yield return ToHolder(membership, NotificationType.MemberRemoved,
            $"{NameOf(member)} ya no forma parte de tu grupo",
            $"Se dio de baja a {NameOf(member)} de tu afiliación.");
    }

    // --- Inscripciones -----------------------------------------------------------------------------

    public static IEnumerable<NewNotification> EnrollmentCreated(MembershipDto membership, Guid enrollmentId) =>
        ForEnrollment(membership, enrollmentId, NotificationType.EnrollmentCreated, (whose, e) => (
            $"Nueva inscripción a {e.SportName}",
            $"{whose} en {e.SportName}, categoría {e.CategoryName}, ya está activa."));

    public static IEnumerable<NewNotification> EnrollmentApproved(MembershipDto membership, Guid enrollmentId) =>
        ForEnrollment(membership, enrollmentId, NotificationType.EnrollmentApproved, (whose, e) => (
            $"Inscripción a {e.SportName} aprobada",
            $"{whose} en {e.SportName}, categoría {e.CategoryName}, fue aprobada."));

    public static IEnumerable<NewNotification> EnrollmentRejected(MembershipDto membership, Guid enrollmentId) =>
        ForEnrollment(membership, enrollmentId, NotificationType.EnrollmentRejected, (whose, e) => (
            $"Inscripción a {e.SportName} rechazada",
            $"{whose} en {e.SportName} fue rechazada. Motivo: {e.RejectionReason}"));

    public static IEnumerable<NewNotification> EnrollmentEnded(MembershipDto membership, Guid enrollmentId) =>
        ForEnrollment(membership, enrollmentId, NotificationType.EnrollmentEnded, (whose, e) => (
            $"Baja de {e.SportName}",
            $"{whose} en {e.SportName} fue dada de baja."));

    public static IEnumerable<NewNotification> EnrollmentCategoryChanged(MembershipDto membership, Guid enrollmentId) =>
        ForEnrollment(membership, enrollmentId, NotificationType.EnrollmentCategoryChanged, (whose, e) => (
            $"Cambio de categoría en {e.SportName}",
            $"{whose} en {e.SportName} pasó a la categoría {e.CategoryName}."));

    /// <summary>Al titular, que es quien paga la cuota.</summary>
    public static IEnumerable<NewNotification> EnrollmentBonified(MembershipDto membership, Guid enrollmentId) =>
        ForHolderOfEnrollment(membership, enrollmentId, NotificationType.EnrollmentBonified, (member, e) => (
            $"Bonificamos el arancel de {e.SportName}",
            $"El arancel de {e.SportName} de {NameOf(member)} no se cobra desde la próxima cuota. " +
            $"Cuota mensual: {Money(membership.MonthlyTotal)}."));

    public static IEnumerable<NewNotification> EnrollmentBonificationRemoved(MembershipDto membership, Guid enrollmentId) =>
        ForHolderOfEnrollment(membership, enrollmentId, NotificationType.EnrollmentBonificationRemoved, (member, e) => (
            $"El arancel de {e.SportName} ya no está bonificado",
            $"El arancel de {e.SportName} de {NameOf(member)} se cobra desde la próxima cuota. " +
            $"Cuota mensual: {Money(membership.MonthlyTotal)}."));

    // --- Entrenadores ------------------------------------------------------------------------------

    public static IEnumerable<NewNotification> CoachAssigned(CoachAssignmentDto assignment)
    {
        yield return Create(assignment.UserId, NotificationType.CoachAssigned,
            $"Eres {RoleOf(assignment.Role)} de {assignment.CategoryName}",
            $"Te asignaron como {RoleOf(assignment.Role)} de {assignment.CategoryName} ({assignment.SportName}) " +
            $"desde el {assignment.From:dd/MM/yyyy}.",
            CoachLink);
    }

    public static IEnumerable<NewNotification> CoachEnded(CoachAssignmentDto assignment)
    {
        yield return Create(assignment.UserId, NotificationType.CoachEnded,
            $"Terminó tu asignación en {assignment.CategoryName}",
            $"Ya no figuras como {RoleOf(assignment.Role)} de {assignment.CategoryName} ({assignment.SportName}).",
            CoachLink);
    }

    // --- Subcomisiones -----------------------------------------------------------------------------

    public static IEnumerable<NewNotification> CommitteeAssigned(CommitteeAssignmentDto assignment)
    {
        yield return Create(assignment.UserId, NotificationType.CommitteeAssigned,
            $"Integras la subcomisión de {assignment.SportName}",
            $"Desde el {assignment.From:dd/MM/yyyy} gestionas los partidos y entrenamientos de todas las categorías " +
            $"de {assignment.SportName}.",
            CommitteeLink);
    }

    public static IEnumerable<NewNotification> CommitteeEnded(CommitteeAssignmentDto assignment)
    {
        yield return Create(assignment.UserId, NotificationType.CommitteeEnded,
            $"Dejaste la subcomisión de {assignment.SportName}",
            $"Ya no figuras en la subcomisión de {assignment.SportName}.",
            CommitteeLink);
    }

    // --- Ayudas ------------------------------------------------------------------------------------

    /// <summary>Al socio inscripto o, si es un menor sin cuenta, a su titular (el texto dice de quién es).</summary>
    private static IEnumerable<NewNotification> ForEnrollment(
        MembershipDto membership,
        Guid enrollmentId,
        NotificationType type,
        Func<string, EnrollmentDto, (string Title, string Body)> text)
    {
        var member = membership.Members.Single(m => m.Enrollments.Any(e => e.Id == enrollmentId));
        var enrollment = member.Enrollments.Single(e => e.Id == enrollmentId);
        var whose = member.UserId is null ? $"La inscripción de {NameOf(member)}" : "Tu inscripción";
        var (title, body) = text(whose, enrollment);
        yield return Create(member.UserId ?? HolderUserId(membership), type, title, body);
    }

    /// <summary>Al titular (lo que cambia es lo que paga), con el miembro y su inscripción.</summary>
    private static IEnumerable<NewNotification> ForHolderOfEnrollment(
        MembershipDto membership,
        Guid enrollmentId,
        NotificationType type,
        Func<MemberDto, EnrollmentDto, (string Title, string Body)> text)
    {
        var member = membership.Members.Single(m => m.Enrollments.Any(e => e.Id == enrollmentId));
        var (title, body) = text(member, member.Enrollments.Single(e => e.Id == enrollmentId));
        yield return ToHolder(membership, type, title, body);
    }

    /// <summary>A los socios con cuenta que siguen en el grupo (o que terminaron con la afiliación).</summary>
    private static IEnumerable<NewNotification> ToGroup(MembershipDto membership, NotificationType type, string title, string body) =>
        membership.Members
            .Where(m => m.UserId is not null && m.Status is not (MemberStatus.Rejected or MemberStatus.Removed))
            .Select(m => Create(m.UserId!.Value, type, title, body));

    private static NewNotification ToHolder(MembershipDto membership, NotificationType type, string title, string body) =>
        Create(HolderUserId(membership), type, title, body);

    private static NewNotification Create(Guid userId, NotificationType type, string title, string body, string link = MembershipLink) =>
        new(userId, type, Trim(title, NotificationLimits.TitleMaxLength), Trim(body, NotificationLimits.BodyMaxLength), link,
            EmailTypes.Contains(type));

    private static MemberDto Holder(MembershipDto membership) => membership.Members.Single(m => m.IsHolder);

    private static Guid HolderUserId(MembershipDto membership) => Holder(membership).UserId!.Value;

    private static string NameOf(MemberDto member) => $"{member.FirstName} {member.LastName}".Trim();

    /// <summary>"$ 42.000" o "$ 42.000,50" (el mismo formato que los avisos de Billing).</summary>
    private static string Money(decimal amount) =>
        "$ " + amount.ToString(decimal.Truncate(amount) == amount ? "N0" : "N2", Culture);

    private static string RoleOf(CoachRole role) => role == CoachRole.HeadCoach ? "entrenador principal" : "ayudante";

    private static string Trim(string text, int maxLength) =>
        text.Length <= maxLength ? text : string.Concat(text.AsSpan(0, maxLength - 1), "…");
}
