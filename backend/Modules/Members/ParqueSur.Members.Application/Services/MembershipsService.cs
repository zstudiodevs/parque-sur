using Microsoft.Extensions.Logging;
using ParqueSur.Members.Application.Exceptions;
using ParqueSur.Members.Application.Extensions;
using ParqueSur.Members.Application.Notifications;
using ParqueSur.Members.Contracts;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Contracts.Repositories;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Shared.Time;
using ParqueSur.Sports.Contracts;
using ParqueSur.Sports.Contracts.Catalog;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Members.Application.Services;

/// <summary>
/// Casos de uso de afiliaciones. Resuelve los usuarios en Users (<see cref="IUserDirectory"/>), delega las reglas
/// en el repositorio/dominio y completa los datos personales de los socios con cuenta en las respuestas.
/// </summary>
internal class MembershipsService(
    ILogger<MembershipsService> logger,
    IMembershipsRepository membershipsRepository,
    IUserDirectory userDirectory,
    ISportsCatalog sportsCatalog,
    MembershipEnricher enricher,
    MembersNotifier notifier,
    ClubClock clock) : IMembershipsService
{
    /// <summary>Franjas de edad real del panel (en este orden); los socios sin fecha cuentan como <c>Unknown</c>.</summary>
    private static readonly (string Key, int Min, int? Max)[] AgeRanges =
        [("0-10", 0, 10), ("11-14", 11, 14), ("15-17", 15, 17), ("18-29", 18, 29), ("30-49", 30, 49), ("50+", 50, null)];

    private const string UnknownKey = "Unknown";

    /// <summary>Con cuántos días de anticipación se avisa que un menor sin cuenta cumple 15.</summary>
    private const int TurningFifteenNoticeDays = 90;

    /// <summary>Edad a la que un menor necesita su propia cuenta (MembershipConstants.DependentMaxAge del dominio).</summary>
    private const int AccountRequiredAge = 15;

    /// <summary>Meses que se pueden pedir en la evolución, y días que abarca el tiempo medio de aprobación.</summary>
    private const int MaxTrendMonths = 24;
    private const int ApprovalWindowDays = 90;

    /// <summary>Máximo de elementos por lista de avisos (el total va aparte).</summary>
    private const int AlertListLimit = 20;

    /// <summary>Máximo de usuarios que se buscan por nombre/email en el listado de administración.</summary>
    private const int SearchUserLimit = 200;
    /// <summary>Tope de filas de la exportación a Excel.</summary>
    public const int MaxExportRows = 10_000;

    // --- Autogestión -------------------------------------------------------------------------------

    public Task<OperationResult<MembershipDto>> GetMyMembershipAsync(Guid userId, CancellationToken cancellationToken) =>
        Run(nameof(GetMyMembershipAsync), userId, async () =>
            await membershipsRepository.GetCurrentMembershipOfUser(userId, cancellationToken)
                ?? throw new NoMembershipException(userId),
            cancellationToken);

    public Task<OperationResult<MembershipDto>> RequestMembershipAsync(Guid userId, RequestMembershipRequest request, CancellationToken cancellationToken) =>
        Run(nameof(RequestMembershipAsync), userId, async () =>
        {
            var user = await RequireUser(userId, cancellationToken);
            return await membershipsRepository.CreateMembership(
                request.PlanId, user.Id, user.BirthDate, requestedByUserId: userId, approvedByUserId: null, cancellationToken);
        }, cancellationToken);

    public Task<OperationResult<MembershipDto>> WithdrawMyMembershipAsync(Guid userId, CancellationToken cancellationToken) =>
        Run(nameof(WithdrawMyMembershipAsync), userId, async () =>
        {
            var membership = await RequireHeldMembership(userId, cancellationToken);
            return await membershipsRepository.Withdraw(membership.Id, cancellationToken);
        }, cancellationToken);

    public Task<OperationResult<MembershipDto>> AddMyMemberWithAccountAsync(Guid userId, AddMemberWithAccountRequest request, CancellationToken cancellationToken)
    {
        Guid addedUserId = default;
        return Run(nameof(AddMyMemberWithAccountAsync), userId, async () =>
        {
            var membership = await RequireHeldMembership(userId, cancellationToken);
            var user = await RequireUserByEmail(request.Email, cancellationToken);
            addedUserId = user.Id;
            return await membershipsRepository.AddMemberWithAccount(membership.Id, user.Id, addedByAdmin: false, cancellationToken);
        }, cancellationToken,
        after => MembersNotifications.MemberAdded(after, LivingMemberOfUser(after, addedUserId)), actorUserId: userId);
    }

    public Task<OperationResult<MembershipDto>> AddMyMinorAsync(Guid userId, AddMinorRequest request, CancellationToken cancellationToken) =>
        Run(nameof(AddMyMinorAsync), userId, async () =>
        {
            var membership = await RequireHeldMembership(userId, cancellationToken);
            return await membershipsRepository.AddMinor(membership.Id, request, addedByAdmin: false, cancellationToken);
        }, cancellationToken);

    public Task<OperationResult<MembershipDto>> RemoveMyMemberAsync(Guid userId, Guid memberId, CancellationToken cancellationToken) =>
        Run(nameof(RemoveMyMemberAsync), userId, async () =>
        {
            var membership = await RequireHeldMembership(userId, cancellationToken);
            return await membershipsRepository.RemoveMember(membership.Id, memberId, cancellationToken);
        }, cancellationToken,
        after => MembersNotifications.MemberRemoved(after, MemberById(after, memberId)), actorUserId: userId);

    // --- Administración ----------------------------------------------------------------------------

    public async Task<OperationResult<MembershipStatsDto>> GetStatsAsync(CancellationToken cancellationToken)
    {
        try
        {
            return OperationResult<MembershipStatsDto>.Success(await membershipsRepository.GetStats(cancellationToken));
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogMembershipsOperationFailed(nameof(GetStatsAsync), null, ex);
            return OperationResult<MembershipStatsDto>.Failure(ex);
        }
    }

    public async Task<OperationResult<RevenueStatsDto>> GetRevenueAsync(CancellationToken cancellationToken)
    {
        try
        {
            var counts = await membershipsRepository.GetRevenueCounts(cancellationToken);
            var sports = (await sportsCatalog.GetSports(counts.ActiveEnrollmentsBySport.Select(s => s.SportId), cancellationToken))
                .ToDictionary(s => s.Id);

            // Misma regla que MembershipEnricher.Enrich: cada inscripción activa no bonificada suma el arancel vigente
            var bySport = counts.ActiveEnrollmentsBySport
                .Select(s =>
                {
                    var sport = sports.GetValueOrDefault(s.SportId);
                    var fee = sport?.CurrentFee;
                    return new RevenueLineDto(
                        s.SportId, sport?.Name ?? string.Empty, s.Count, fee, (fee ?? 0) * (s.Count - s.Bonified), s.Bonified);
                })
                .OrderByDescending(l => l.Subtotal)
                .ThenBy(l => l.Name)
                .ToList();
            var byPlan = counts.ByPlan.OrderByDescending(l => l.Subtotal).ThenBy(l => l.Name).ToList();

            var planFees = byPlan.Sum(l => l.Subtotal);
            var sportFees = bySport.Sum(l => l.Subtotal);
            return OperationResult<RevenueStatsDto>.Success(
                new RevenueStatsDto(planFees, sportFees, planFees + sportFees, byPlan, bySport));
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogMembershipsOperationFailed(nameof(GetRevenueAsync), null, ex);
            return OperationResult<RevenueStatsDto>.Failure(ex);
        }
    }

    public async Task<OperationResult<CompositionStatsDto>> GetCompositionAsync(CancellationToken cancellationToken)
    {
        try
        {
            var data = await membershipsRepository.GetCompositionData(cancellationToken);
            var users = await enricher.UsersById(
                data.Members.Where(m => m.UserId is not null).Select(m => m.UserId!.Value), cancellationToken);

            // Los menores sin cuenta tienen sus datos en Members; los demás, en Users (null si el usuario ya no existe)
            var people = data.Members
                .Select(m => m.UserId is { } id
                    ? users.TryGetValue(id, out var user) ? (BirthDate: (DateOnly?)user.BirthDate, Gender: (Gender?)user.Gender) : (null, null)
                    : (m.BirthDate, m.Gender))
                .ToList();

            var today = clock.Today;
            var ages = people.Select(p => p.BirthDate is { } birthDate ? Age.On(birthDate, today) : (int?)null).ToList();

            List<CountByKeyDto> byGender =
            [
                new(nameof(Gender.Female), people.Count(p => p.Gender == Gender.Female)),
                new(nameof(Gender.Male), people.Count(p => p.Gender == Gender.Male)),
            ];
            var unknownGender = people.Count(p => p.Gender is null);
            if (unknownGender > 0)
                byGender.Add(new(UnknownKey, unknownGender));

            var byAge = AgeRanges
                .Select(r => new CountByKeyDto(r.Key, ages.Count(a => a >= r.Min && (r.Max is null || a <= r.Max))))
                .ToList();
            var unknownAge = ages.Count(a => a is null);
            if (unknownAge > 0)
                byAge.Add(new(UnknownKey, unknownAge));

            return OperationResult<CompositionStatsDto>.Success(new CompositionStatsDto(
                data.Members.Count,
                data.Members.Count(m => m.UserId is null),
                data.ByPlan,
                byGender,
                byAge));
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogMembershipsOperationFailed(nameof(GetCompositionAsync), null, ex);
            return OperationResult<CompositionStatsDto>.Failure(ex);
        }
    }

    public async Task<OperationResult<AlertsDto>> GetAlertsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var today = clock.Today;
            var data = await membershipsRepository.GetAlertsData(
                today.AddDays(TurningFifteenNoticeDays).AddYears(-AccountRequiredAge), cancellationToken);

            var userIds = data.Minors.Where(m => m.HolderUserId is not null).Select(m => m.HolderUserId!.Value)
                .Concat(data.ActiveEnrollments.Where(e => e.UserId is not null).Select(e => e.UserId!.Value));
            var users = await enricher.UsersById(userIds, cancellationToken);

            var turningFifteen = data.Minors
                .Select(m =>
                {
                    var holder = m.HolderUserId is { } id ? users.GetValueOrDefault(id) : null;
                    return new TurningFifteenAlertDto(
                        m.MemberId,
                        m.MembershipId,
                        m.FirstName,
                        m.LastName,
                        m.BirthDate.AddYears(AccountRequiredAge),
                        holder is null ? null : $"{holder.FirstName} {holder.LastName}",
                        holder?.Email);
                })
                .OrderBy(a => a.TurnsFifteenOn)
                .ToList();

            // Edad deportiva del año que viene contra los límites de la categoría actual
            var year = today.Year + 1;
            var categories = (await sportsCatalog.GetCategories(data.ActiveEnrollments.Select(e => e.CategoryId), cancellationToken))
                .ToDictionary(c => c.Id);
            var mismatches = data.ActiveEnrollments
                .Select(e =>
                {
                    var user = e.UserId is { } id ? users.GetValueOrDefault(id) : null;
                    var birthDate = user?.BirthDate ?? e.BirthDate;
                    var category = categories.GetValueOrDefault(e.CategoryId);
                    if (birthDate is null || category is null)
                        return null;

                    var sportAge = SportAge.For(birthDate.Value, year);
                    var fits = (category.MinAge is null || sportAge >= category.MinAge)
                        && (category.MaxAge is null || sportAge <= category.MaxAge);
                    return fits
                        ? null
                        : new CategoryAgeAlertDto(
                            e.EnrollmentId,
                            e.MembershipId,
                            e.MemberId,
                            user?.FirstName ?? e.FirstName ?? string.Empty,
                            user?.LastName ?? e.LastName ?? string.Empty,
                            category.SportName,
                            category.Name,
                            category.MinAge,
                            category.MaxAge,
                            sportAge);
                })
                .OfType<CategoryAgeAlertDto>()
                .OrderBy(a => a.SportName)
                .ThenBy(a => a.CategoryName)
                .ThenBy(a => a.LastName)
                .ThenBy(a => a.FirstName)
                .ToList();

            return OperationResult<AlertsDto>.Success(new AlertsDto(
                [.. turningFifteen.Take(AlertListLimit)],
                turningFifteen.Count,
                year,
                [.. mismatches.Take(AlertListLimit)],
                mismatches.Count));
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogMembershipsOperationFailed(nameof(GetAlertsAsync), null, ex);
            return OperationResult<AlertsDto>.Failure(ex);
        }
    }

    public async Task<OperationResult<TrendsDto>> GetTrendsAsync(int months, CancellationToken cancellationToken)
    {
        try
        {
            return OperationResult<TrendsDto>.Success(await membershipsRepository.GetTrends(
                Math.Clamp(months, 1, MaxTrendMonths), ApprovalWindowDays, cancellationToken));
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogMembershipsOperationFailed(nameof(GetTrendsAsync), null, ex);
            return OperationResult<TrendsDto>.Failure(ex);
        }
    }

    public async Task<OperationResult<PagedResult<MembershipSummaryDto>>> SearchAsync(
        MembershipSearchFilter filter, int page, int pageSize, CancellationToken cancellationToken)
    {
        try
        {
            var users = await ResolveUserFilter(filter, cancellationToken);
            var result = await membershipsRepository.SearchMemberships(filter, users, page, pageSize, cancellationToken);

            var holders = await enricher.UsersById(result.Items.Select(i => i.HolderUserId), cancellationToken);
            var items = result.Items
                .Select(item => holders.TryGetValue(item.HolderUserId, out var holder)
                    ? item with { HolderName = $"{holder.FirstName} {holder.LastName}", HolderEmail = holder.Email }
                    : item)
                .ToList();
            return OperationResult<PagedResult<MembershipSummaryDto>>.Success(result with { Items = items });
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogMembershipsOperationFailed(nameof(SearchAsync), null, ex);
            return OperationResult<PagedResult<MembershipSummaryDto>>.Failure(ex);
        }
    }

    public async Task<OperationResult<IReadOnlyList<MembershipExportRow>>> ExportAsync(
        MembershipSearchFilter filter, CancellationToken cancellationToken)
    {
        try
        {
            var users = await ResolveUserFilter(filter, cancellationToken);
            var rows = await membershipsRepository.ExportMemberships(filter, users, MaxExportRows, cancellationToken);

            // Nombre, email y teléfono de los miembros con cuenta (los menores sin cuenta traen los suyos)
            var accounts = await enricher.UsersById(
                rows.SelectMany(r => r.Members).Where(m => m.UserId is not null).Select(m => m.UserId!.Value), cancellationToken);
            IReadOnlyList<MembershipExportRow> result = [.. rows.Select(row => row with
            {
                Members = [.. row.Members.Select(m => m.UserId is { } id && accounts.TryGetValue(id, out var user)
                    ? m with { FirstName = user.FirstName, LastName = user.LastName, Email = user.Email, PhoneNumber = user.PhoneNumber }
                    : m)],
            })];
            return OperationResult<IReadOnlyList<MembershipExportRow>>.Success(result);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogMembershipsOperationFailed(nameof(ExportAsync), null, ex);
            return OperationResult<IReadOnlyList<MembershipExportRow>>.Failure(ex);
        }
    }

    /// <summary>Lo que los filtros necesitan de Users: quiénes coinciden con la búsqueda y quiénes son del género.</summary>
    private async Task<MembershipUserFilter> ResolveUserFilter(MembershipSearchFilter filter, CancellationToken cancellationToken)
    {
        var searchUserIds = string.IsNullOrWhiteSpace(filter.Search)
            ? null
            : await userDirectory.SearchIds(filter.Search, SearchUserLimit, cancellationToken);
        var genderUserIds = filter.Gender is { } gender
            ? await userDirectory.IdsByGender(gender, cancellationToken)
            : null;
        return new MembershipUserFilter(searchUserIds, genderUserIds);
    }

    public Task<OperationResult<MembershipDto>> GetAsync(Guid membershipId, CancellationToken cancellationToken) =>
        Run(nameof(GetAsync), membershipId, () => membershipsRepository.GetMembership(membershipId, cancellationToken), cancellationToken);

    public Task<OperationResult<MembershipDto>> CreateAsync(Guid adminUserId, CreateMembershipRequest request, CancellationToken cancellationToken) =>
        Run(nameof(CreateAsync), null, async () =>
        {
            var user = await RequireUserByEmail(request.Email, cancellationToken);
            return await membershipsRepository.CreateMembership(
                request.PlanId, user.Id, user.BirthDate, requestedByUserId: adminUserId, approvedByUserId: adminUserId, cancellationToken);
        }, cancellationToken,
        MembersNotifications.MembershipCreated, actorUserId: adminUserId);

    public Task<OperationResult<MembershipDto>> ApproveAsync(Guid membershipId, Guid adminUserId, ApproveMembershipRequest request, CancellationToken cancellationToken)
    {
        MembershipDto? before = null;
        return Run(nameof(ApproveAsync), membershipId, async () =>
        {
            // La edad del titular (vive en Users) decide si el grupo puede pasar a un plan familiar
            before = await membershipsRepository.GetMembership(membershipId, cancellationToken);
            var holder = await RequireUser(HolderUserId(before), cancellationToken);
            return await membershipsRepository.Approve(membershipId, adminUserId, request.PlanId, holder.BirthDate, cancellationToken);
        }, cancellationToken,
        after => MembersNotifications.MembershipApproved(before!, after), actorUserId: adminUserId);
    }

    public Task<OperationResult<MembershipDto>> ChangePlanAsync(Guid membershipId, Guid adminUserId, ChangePlanRequest request, CancellationToken cancellationToken)
    {
        MembershipDto? before = null;
        return Run(nameof(ChangePlanAsync), membershipId, async () =>
        {
            // La edad del titular (vive en Users) decide si el grupo puede pasar a un plan familiar
            before = await membershipsRepository.GetMembership(membershipId, cancellationToken);
            var holder = await RequireUser(HolderUserId(before), cancellationToken);
            return await membershipsRepository.ChangePlan(membershipId, request.PlanId, holder.BirthDate, cancellationToken);
        }, cancellationToken,
        after => MembersNotifications.MembershipPlanChanged(before!, after), actorUserId: adminUserId);
    }

    public Task<OperationResult<MembershipDto>> RejectAsync(Guid membershipId, Guid adminUserId, RejectMembershipRequest request, CancellationToken cancellationToken) =>
        Run(nameof(RejectAsync), membershipId, () => membershipsRepository.Reject(membershipId, adminUserId, request.Reason, cancellationToken), cancellationToken,
            MembersNotifications.MembershipRejected, actorUserId: adminUserId);

    public Task<OperationResult<MembershipDto>> SuspendAsync(Guid membershipId, CancellationToken cancellationToken) =>
        Run(nameof(SuspendAsync), membershipId, () => membershipsRepository.Suspend(membershipId, cancellationToken), cancellationToken,
            MembersNotifications.MembershipSuspended);

    public Task<OperationResult<MembershipDto>> ReactivateAsync(Guid membershipId, CancellationToken cancellationToken) =>
        Run(nameof(ReactivateAsync), membershipId, () => membershipsRepository.Reactivate(membershipId, cancellationToken), cancellationToken,
            MembersNotifications.MembershipReactivated);

    public Task<OperationResult<MembershipDto>> CancelAsync(Guid membershipId, CancellationToken cancellationToken) =>
        Run(nameof(CancelAsync), membershipId, () => membershipsRepository.Cancel(membershipId, cancellationToken), cancellationToken,
            MembersNotifications.MembershipCancelled);

    public Task<OperationResult<MembershipDto>> AddMemberWithAccountAsync(Guid membershipId, AddMemberWithAccountRequest request, CancellationToken cancellationToken)
    {
        Guid addedUserId = default;
        return Run(nameof(AddMemberWithAccountAsync), membershipId, async () =>
        {
            var user = await RequireUserByEmail(request.Email, cancellationToken);
            addedUserId = user.Id;
            return await membershipsRepository.AddMemberWithAccount(membershipId, user.Id, addedByAdmin: true, cancellationToken);
        }, cancellationToken,
        after => MembersNotifications.MemberAdded(after, LivingMemberOfUser(after, addedUserId)));
    }

    public Task<OperationResult<MembershipDto>> AddMinorAsync(Guid membershipId, AddMinorRequest request, CancellationToken cancellationToken) =>
        Run(nameof(AddMinorAsync), membershipId, () => membershipsRepository.AddMinor(membershipId, request, addedByAdmin: true, cancellationToken), cancellationToken,
            // El menor recién agregado es el último sin cuenta que se sumó
            after => MembersNotifications.MemberAdded(after, after.Members.Where(m => m.UserId is null).MaxBy(m => m.JoinedAt)!));

    public Task<OperationResult<MembershipDto>> ApproveMemberAsync(Guid membershipId, Guid memberId, CancellationToken cancellationToken) =>
        Run(nameof(ApproveMemberAsync), membershipId, () => membershipsRepository.ApproveMember(membershipId, memberId, cancellationToken), cancellationToken,
            after => MembersNotifications.MemberApproved(after, MemberById(after, memberId)));

    public Task<OperationResult<MembershipDto>> RejectMemberAsync(Guid membershipId, Guid memberId, CancellationToken cancellationToken) =>
        Run(nameof(RejectMemberAsync), membershipId, () => membershipsRepository.RejectMember(membershipId, memberId, cancellationToken), cancellationToken,
            after => MembersNotifications.MemberRejected(after, MemberById(after, memberId)));

    public Task<OperationResult<MembershipDto>> RemoveMemberAsync(Guid membershipId, Guid memberId, CancellationToken cancellationToken) =>
        Run(nameof(RemoveMemberAsync), membershipId, () => membershipsRepository.RemoveMember(membershipId, memberId, cancellationToken), cancellationToken,
            after => MembersNotifications.MemberRemoved(after, MemberById(after, memberId)));

    // --- Ayudas ------------------------------------------------------------------------------------

    /// <summary>La afiliación actual del usuario, que debe ser su titular (solo el titular la gestiona).</summary>
    private async Task<MembershipDto> RequireHeldMembership(Guid userId, CancellationToken cancellationToken)
    {
        var membership = await membershipsRepository.GetCurrentMembershipOfUser(userId, cancellationToken)
            ?? throw new NoMembershipException(userId);
        if (HolderUserId(membership) != userId)
            throw new NotMembershipHolderException(userId);
        return membership;
    }

    private async Task<UserSummaryDto> RequireUser(Guid userId, CancellationToken cancellationToken) =>
        await userDirectory.GetById(userId, cancellationToken) ?? throw new UserAccountNotFoundException(userId);

    private async Task<UserSummaryDto> RequireUserByEmail(string email, CancellationToken cancellationToken) =>
        await userDirectory.FindByEmail(email ?? string.Empty, cancellationToken) ?? throw new MemberUserNotFoundException(email ?? string.Empty);

    private static Guid HolderUserId(MembershipDto membership) =>
        membership.Members.Single(m => m.IsHolder).UserId!.Value;

    private static MemberDto MemberById(MembershipDto membership, Guid memberId) =>
        membership.Members.Single(m => m.Id == memberId);

    /// <summary>El miembro vivo del usuario (el que se acaba de sumar; antes pudo estar y haber sido dado de baja).</summary>
    private static MemberDto LivingMemberOfUser(MembershipDto membership, Guid userId) =>
        membership.Members.Single(m => m.UserId == userId && m.Status is MemberStatus.Pending or MemberStatus.Active);

    /// <summary>
    /// Ejecuta la operación, completa la respuesta con datos de Users y Sports y traduce las excepciones a un
    /// resultado fallido. Si la operación salió bien, publica las notificaciones que arma <paramref name="notify"/>
    /// (salvo a <paramref name="actorUserId"/>).
    /// </summary>
    private async Task<OperationResult<MembershipDto>> Run(
        string operation,
        Guid? target,
        Func<Task<MembershipDto>> action,
        CancellationToken cancellationToken,
        Func<MembershipDto, IEnumerable<NewNotification>>? notify = null,
        Guid? actorUserId = null)
    {
        try
        {
            var membership = await enricher.Enrich(await action(), cancellationToken);
            if (notify is not null)
                await notifier.NotifyAsync(operation, () => notify(membership), actorUserId);
            return OperationResult<MembershipDto>.Success(membership);
        }
        catch (Exception ex) when (ex is DomainException or PersistenceException)
        {
            logger.LogMembershipsOperationFailed(operation, target, ex);
            return OperationResult<MembershipDto>.Failure(ex);
        }
    }
}
