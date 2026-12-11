using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using ParqueSur.Members.Application.Notifications;
using ParqueSur.Members.Application.Services;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Contracts.Repositories;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Shared.Time;
using ParqueSur.Sports.Contracts.Catalog;
using ParqueSur.Testing;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Members.Application.Tests;

/// <summary>
/// Base de los tests de Application de Members: repositorios, directorio de Users y catálogo de Sports sustituidos.
/// El directorio y el catálogo se cargan con datos (<see cref="GivenUsers"/>, <see cref="GivenCategories"/>,
/// <see cref="GivenSports"/>) y, como los reales, devuelven solo lo que se les pide.
/// </summary>
public abstract class MembersServiceTest
{
    protected static readonly CancellationToken Ct = CancellationToken.None;
    protected static readonly Guid AdminId = Guid.NewGuid();

    /// <summary>Reloj del club de los tests (27/09/2026 en Argentina), el que reciben los servicios.</summary>
    private protected static readonly ClubClock Clock = new TestClock().Club;

    protected static DateOnly Today => Clock.Today;

    private protected readonly IMembershipsRepository memberships = Substitute.For<IMembershipsRepository>();
    private protected readonly ICoachesRepository coaches = Substitute.For<ICoachesRepository>();
    private protected readonly ICommitteesRepository committees = Substitute.For<ICommitteesRepository>();
    private protected readonly IPlansRepository plans = Substitute.For<IPlansRepository>();
    private protected readonly IUserDirectory directory = Substitute.For<IUserDirectory>();
    private protected readonly ISportsCatalog catalog = Substitute.For<ISportsCatalog>();
    private protected readonly INotificationPublisher notifications = Substitute.For<INotificationPublisher>();

    private readonly List<UserSummaryDto> users = [];
    private readonly List<CategoryInfoDto> categories = [];
    private readonly List<SportInfoDto> sports = [];

    protected MembersServiceTest()
    {
        directory.GetByIds(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => (IReadOnlyList<UserSummaryDto>)[.. users.Where(u => call.Arg<IEnumerable<Guid>>().Contains(u.Id))]);
        directory.GetById(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => users.SingleOrDefault(u => u.Id == call.Arg<Guid>()));
        directory.FindByEmail(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => users.SingleOrDefault(u => string.Equals(u.Email, call.Arg<string>().Trim(), StringComparison.OrdinalIgnoreCase)));
        catalog.GetCategories(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => (IReadOnlyList<CategoryInfoDto>)[.. categories.Where(c => call.Arg<IEnumerable<Guid>>().Contains(c.Id))]);
        catalog.GetSports(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => (IReadOnlyList<SportInfoDto>)[.. sports.Where(s => call.Arg<IEnumerable<Guid>>().Contains(s.Id))]);
    }

    protected void GivenUsers(params UserSummaryDto[] values) => users.AddRange(values);

    protected void GivenCategories(params CategoryInfoDto[] values) => categories.AddRange(values);

    protected void GivenSports(params SportInfoDto[] values) => sports.AddRange(values);

    // --- Servicios -------------------------------------------------------------------------------

    private protected MembershipEnricher Enricher() => new(directory, catalog);

    private protected MembersNotifier Notifier() => new(NullLogger<MembersNotifier>.Instance, notifications);

    private protected MembershipsService MembershipsService() =>
        new(NullLogger<MembershipsService>.Instance, memberships, directory, catalog, Enricher(), Notifier(), Clock);

    private protected EnrollmentsService EnrollmentsService(ClubClock? clock = null) =>
        new(NullLogger<EnrollmentsService>.Instance, memberships, catalog, Enricher(), Notifier(), clock ?? Clock);

    private protected CoachesService CoachesService() =>
        new(NullLogger<CoachesService>.Instance, coaches, committees, memberships, directory, catalog, Enricher(), Notifier(), Clock);

    private protected CommitteesService CommitteesService() =>
        new(NullLogger<CommitteesService>.Instance, committees, memberships, directory, catalog, Enricher(), Notifier(), Clock);

    // --- Notificaciones --------------------------------------------------------------------------

    /// <summary>Todo lo que se publicó (en todas las llamadas al publicador), en orden.</summary>
    private protected IReadOnlyList<NewNotification> Published() =>
        [.. notifications.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(INotificationPublisher.PublishAsync))
            .SelectMany(c => (IReadOnlyCollection<NewNotification>)c.GetArguments()[0]!)];

    /// <summary>La única notificación publicada para el usuario.</summary>
    private protected NewNotification PublishedTo(Guid userId) => Assert.Single(Published(), n => n.UserId == userId);

    private protected PlansService PlansService() => new(NullLogger<PlansService>.Instance, plans);

    // --- Resultados ------------------------------------------------------------------------------

    protected static T Success<T>(OperationResult<T> result)
    {
        Assert.True(result.IsSuccess, $"{result.ErrorCode}: {result.ErrorMessage}");
        return result.Value!;
    }

    /// <summary>El contrato con la API: tipo de error (status HTTP) y código (lo traduce el frontend).</summary>
    protected static void AssertFailure<T>(OperationResult<T> result, OperationErrorType type, string code)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal((type, code), (result.ErrorType, result.ErrorCode));
        Assert.False(string.IsNullOrEmpty(result.ErrorMessage));
    }

    // --- Datos -----------------------------------------------------------------------------------

    protected static UserSummaryDto User(
        string firstName = "Juana", string lastName = "Pérez", DateOnly? birthDate = null, Gender gender = Gender.Female) =>
        new(Guid.NewGuid(), firstName, lastName, $"{firstName.ToLowerInvariant()}@parquesur.test", birthDate ?? Today.AddYears(-40), gender);

    /// <summary>Socio con cuenta tal como sale del repositorio: sin datos personales (viven en Users).</summary>
    protected static MemberDto AccountMember(
        Guid userId, bool isHolder = false, MemberStatus status = MemberStatus.Active, params EnrollmentDto[] enrollments) =>
        WithEnrollments(
            new MemberDto(Guid.NewGuid(), userId, 100, status, isHolder, string.Empty, string.Empty, null, default, default, DateTime.UtcNow, []),
            enrollments);

    /// <summary>Menor sin cuenta: sus datos personales viven en Members.</summary>
    protected static MemberDto Minor(
        string firstName = "Lucía", DateOnly? birthDate = null, Gender gender = Gender.Female, params EnrollmentDto[] enrollments) =>
        WithEnrollments(
            new MemberDto(Guid.NewGuid(), null, 101, MemberStatus.Active, false, firstName, "Pérez", null,
                birthDate ?? Today.AddYears(-8), gender, DateTime.UtcNow, []),
            enrollments);

    /// <summary>Inscripción tal como sale del repositorio: sin nombres de deporte ni categoría.</summary>
    protected static EnrollmentDto Enrollment(Guid sportId, Guid categoryId, EnrollmentStatus status = EnrollmentStatus.Active) =>
        new(Guid.NewGuid(), Guid.Empty, sportId, string.Empty, categoryId, string.Empty, default, status, DateTime.UtcNow, null, null, null);

    protected static MembershipDto Membership(decimal? planFee = 10000, params MemberDto[] members) =>
        new(
            Guid.NewGuid(),
            MembershipStatus.Active,
            new MembershipPlanInfoDto(Guid.NewGuid(), "Grupo familiar", PlanKind.Family),
            planFee is { } amount ? new PlanFeeDto(Guid.NewGuid(), amount, Today.AddMonths(-1)) : null,
            DateTime.UtcNow,
            null,
            null,
            members,
            [],
            planFee ?? 0);

    /// <summary>La misma afiliación con un plan bonificado ("Secretaría"), como la arma el repositorio.</summary>
    protected static MembershipDto BonifiedPlan(MembershipDto membership) =>
        membership with { Plan = membership.Plan with { Name = "Secretaría", IsBonified = true }, MonthlyTotal = 0 };

    protected static EnrollmentDto Bonified(EnrollmentDto enrollment) => enrollment with { IsBonified = true };

    protected static CategoryInfoDto CategoryInfo(
        Guid? sportId = null, string sportName = "Hockey", string name = "Sub 14", CategoryGender gender = CategoryGender.Female,
        int? minAge = null, int? maxAge = null, bool isAvailable = true) =>
        new(Guid.NewGuid(), sportId ?? Guid.NewGuid(), sportName, name, gender, minAge, maxAge, isAvailable);

    protected static SportInfoDto SportInfo(Guid id, string name = "Hockey", decimal? currentFee = 1500) =>
        new(id, name, true, currentFee);

    private static MemberDto WithEnrollments(MemberDto member, EnrollmentDto[] enrollments) =>
        member with { Enrollments = [.. enrollments.Select(e => e with { MemberId = member.Id })] };
}
