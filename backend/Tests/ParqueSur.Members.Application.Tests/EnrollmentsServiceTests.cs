using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Pagination;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Sports.Contracts;
using ParqueSur.Sports.Contracts.Catalog;
using ParqueSur.Testing;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Members.Application.Tests;

public class EnrollmentsServiceTests : MembersServiceTest
{
    private readonly IEnrollmentsService service;
    private readonly CategoryInfoDto category = CategoryInfo(sportName: "Hockey", name: "Sub 14", minAge: 13, maxAge: 14);

    // Grupo: titular (Juana), socio adulto con cuenta (Tomás, varón) y menor sin cuenta (Lucía)
    private readonly UserSummaryDto holderUser = User("Juana", birthDate: new DateOnly(1985, 1, 1), gender: Gender.Female);
    private readonly UserSummaryDto adultUser = User("Tomás", birthDate: new DateOnly(2000, 6, 1), gender: Gender.Male);
    private readonly MemberDto holder;
    private readonly MemberDto adult;
    private readonly MemberDto minor;
    private readonly MembershipDto membership;

    public EnrollmentsServiceTests()
    {
        service = EnrollmentsService();
        GivenUsers(holderUser, adultUser);
        GivenCategories(category);
        GivenSports(SportInfo(category.SportId, "Hockey"));
        holder = AccountMember(holderUser.Id, isHolder: true, enrollments: [Enrollment(category.SportId, category.Id, EnrollmentStatus.Pending)]);
        adult = AccountMember(adultUser.Id, enrollments: [Enrollment(category.SportId, category.Id)]);
        minor = Minor("Lucía", new DateOnly(2013, 3, 1), Gender.Female, [Enrollment(category.SportId, category.Id)]);
        membership = Membership(10000, holder, adult, minor);
        foreach (var userId in new[] { holderUser.Id, adultUser.Id })
            memberships.GetCurrentMembershipOfUser(userId, Arg.Any<CancellationToken>()).Returns(membership);
        memberships.GetMembership(membership.Id, Arg.Any<CancellationToken>()).Returns(membership);
        memberships.Enroll(default, default, default!, default, default, default, default, Ct).ReturnsForAnyArgs(membership);
        memberships.EndEnrollment(default, default, Ct).ReturnsForAnyArgs(membership);
        memberships.ChangeEnrollmentCategory(default, default, default!, default, default, Ct).ReturnsForAnyArgs(membership);
    }

    private EnrollmentCategoryDto ExpectedCategory =>
        new(category.Id, category.SportId, category.Gender, category.MinAge, category.MaxAge, category.IsAvailable);

    private static int SportAgeThisYear(DateOnly birthDate) => SportAge.For(birthDate, Today.Year);

    // --- Autogestión: inscribir ------------------------------------------------------------------

    [Fact]
    public async Task EnrollMyMember_HolderEnrollsMinorWithMinorData()
    {
        Success(await service.EnrollMyMemberAsync(holderUser.Id, minor.Id, new EnrollRequest(category.Id), Ct));

        await memberships.Received(1).Enroll(
            membership.Id, minor.Id, ExpectedCategory, Gender.Female, SportAgeThisYear(minor.BirthDate),
            holderUser.Id, null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnrollMyMember_AccountMemberEnrollsHimselfWithUserData()
    {
        Success(await service.EnrollMyMemberAsync(adultUser.Id, adult.Id, new EnrollRequest(category.Id), Ct));

        // Género y nacimiento vienen de Users (el repositorio no los tiene)
        await memberships.Received(1).Enroll(
            membership.Id, adult.Id, ExpectedCategory, Gender.Male, SportAgeThisYear(adultUser.BirthDate),
            adultUser.Id, null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnrollMyMember_SportAgeUsesTheClubYear()
    {
        // 01/01/2027 a la 01:00 UTC: en Argentina todavía es 31/12/2026
        var clock = new TestClock();
        clock.SetUtcNow(new DateTime(2027, 1, 1, 1, 0, 0, DateTimeKind.Utc));

        Success(await EnrollmentsService(clock.Club).EnrollMyMemberAsync(holderUser.Id, minor.Id, new EnrollRequest(category.Id), Ct));

        await memberships.Received(1).Enroll(
            membership.Id, minor.Id, ExpectedCategory, Gender.Female, SportAge.For(minor.BirthDate, 2026),
            holderUser.Id, null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnrollMyMember_NonHolderEnrollingOthers_ReturnsForbidden()
    {
        var result = await service.EnrollMyMemberAsync(adultUser.Id, minor.Id, new EnrollRequest(category.Id), Ct);

        AssertFailure(result, OperationErrorType.Forbidden, "CannotManageMember");
        await memberships.DidNotReceiveWithAnyArgs().Enroll(default, default, default!, default, default, default, default, Ct);
    }

    [Fact]
    public async Task EnrollMyMember_MemberOfAnotherMembership_ReturnsNotFound() =>
        AssertFailure(
            await service.EnrollMyMemberAsync(holderUser.Id, Guid.NewGuid(), new EnrollRequest(category.Id), Ct),
            OperationErrorType.NotFound, "MemberNotInMembership");

    [Fact]
    public async Task EnrollMyMember_WithoutMembership_ReturnsNotFound() =>
        AssertFailure(
            await service.EnrollMyMemberAsync(Guid.NewGuid(), minor.Id, new EnrollRequest(category.Id), Ct),
            OperationErrorType.NotFound, "NoMembership");

    [Fact]
    public async Task EnrollMyMember_UnknownCategory_ReturnsNotFound()
    {
        var result = await service.EnrollMyMemberAsync(holderUser.Id, minor.Id, new EnrollRequest(Guid.NewGuid()), Ct);

        AssertFailure(result, OperationErrorType.NotFound, "EnrollmentCategoryNotFound");
        await memberships.DidNotReceiveWithAnyArgs().Enroll(default, default, default!, default, default, default, default, Ct);
    }

    [Fact]
    public async Task EnrollMyMember_DomainRuleViolated_ReturnsValidation()
    {
        memberships.Enroll(default, default, default!, default, default, default, default, Ct)
            .ThrowsAsyncForAnyArgs(new CategoryAgeMismatchException(9));

        var result = await service.EnrollMyMemberAsync(holderUser.Id, minor.Id, new EnrollRequest(category.Id), Ct);

        AssertFailure(result, OperationErrorType.Validation, "CategoryAgeMismatch");
    }

    // --- Autogestión: baja -----------------------------------------------------------------------

    [Fact]
    public async Task EndMyEnrollment_HolderEndsMinorEnrollment()
    {
        var enrollmentId = minor.Enrollments[0].Id;

        Success(await service.EndMyEnrollmentAsync(holderUser.Id, enrollmentId, Ct));

        await memberships.Received(1).EndEnrollment(membership.Id, enrollmentId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EndMyEnrollment_AccountMemberEndsOwn() =>
        Success(await service.EndMyEnrollmentAsync(adultUser.Id, adult.Enrollments[0].Id, Ct));

    [Fact]
    public async Task EndMyEnrollment_NonHolderEndingOthers_ReturnsForbidden()
    {
        AssertFailure(await service.EndMyEnrollmentAsync(adultUser.Id, holder.Enrollments[0].Id, Ct), OperationErrorType.Forbidden, "CannotManageMember");
        await memberships.DidNotReceiveWithAnyArgs().EndEnrollment(default, default, Ct);
    }

    [Fact]
    public async Task EndMyEnrollment_UnknownEnrollment_ReturnsNotFound() =>
        AssertFailure(await service.EndMyEnrollmentAsync(holderUser.Id, Guid.NewGuid(), Ct), OperationErrorType.NotFound, "MemberNotInMembership");

    // --- Administración --------------------------------------------------------------------------

    [Fact]
    public async Task Enroll_ByAdmin_IsApprovedAtOnce()
    {
        Success(await service.EnrollAsync(membership.Id, minor.Id, AdminId, new EnrollRequest(category.Id), Ct));

        await memberships.Received(1).Enroll(
            membership.Id, minor.Id, ExpectedCategory, Gender.Female, SportAgeThisYear(minor.BirthDate),
            AdminId, AdminId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Enroll_ByAdmin_UnknownMember_ReturnsNotFound() =>
        AssertFailure(
            await service.EnrollAsync(membership.Id, Guid.NewGuid(), AdminId, new EnrollRequest(category.Id), Ct),
            OperationErrorType.NotFound, "MemberNotInMembership");

    [Fact]
    public async Task ReviewAndEnd_DelegateToRepository()
    {
        var enrollmentId = holder.Enrollments[0].Id;
        memberships.ApproveEnrollment(membership.Id, enrollmentId, AdminId, Arg.Any<CancellationToken>()).Returns(membership);
        memberships.RejectEnrollment(membership.Id, enrollmentId, AdminId, "Cupo completo", Arg.Any<CancellationToken>()).Returns(membership);

        Success(await service.ApproveAsync(membership.Id, enrollmentId, AdminId, Ct));
        Success(await service.RejectAsync(membership.Id, enrollmentId, AdminId, new RejectEnrollmentRequest("Cupo completo"), Ct));
        Success(await service.EndAsync(membership.Id, enrollmentId, Ct));

        await memberships.Received(1).EndEnrollment(membership.Id, enrollmentId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeCategory_UsesMemberData()
    {
        var target = CategoryInfo(category.SportId, "Hockey", "Sub 16", minAge: 15, maxAge: 16);
        GivenCategories(target);
        var enrollmentId = adult.Enrollments[0].Id;

        Success(await service.ChangeCategoryAsync(membership.Id, enrollmentId, new ChangeEnrollmentCategoryRequest(target.Id), Ct));

        await memberships.Received(1).ChangeEnrollmentCategory(
            membership.Id, enrollmentId,
            new EnrollmentCategoryDto(target.Id, target.SportId, target.Gender, 15, 16, true),
            Gender.Male, SportAgeThisYear(adultUser.BirthDate), Arg.Any<CancellationToken>());
    }

    // --- Bonificación ------------------------------------------------------------------------------

    [Fact]
    public async Task Bonify_DelegatesAndNotifiesTheHolder()
    {
        var enrollmentId = adult.Enrollments[0].Id;
        var bonified = membership with
        {
            Members = [holder, adult with { Enrollments = [Bonified(adult.Enrollments[0])] }, minor],
        };
        memberships.BonifyEnrollment(membership.Id, enrollmentId, AdminId, Arg.Any<CancellationToken>()).Returns(bonified);

        var result = Success(await service.BonifyAsync(membership.Id, enrollmentId, AdminId, Ct));

        Assert.True(result.Members[1].Enrollments[0].IsBonified);
        // Lo paga el titular: el aviso es para él, aunque la inscripción sea de otro socio con cuenta
        var notification = Assert.Single(Published());
        Assert.Equal((holderUser.Id, NotificationType.EnrollmentBonified), (notification.UserId, notification.Type));
    }

    [Fact]
    public async Task RemoveBonification_DelegatesAndNotifiesTheHolder()
    {
        var enrollmentId = minor.Enrollments[0].Id;
        memberships.RemoveEnrollmentBonification(membership.Id, enrollmentId, Arg.Any<CancellationToken>()).Returns(membership);

        Success(await service.RemoveBonificationAsync(membership.Id, enrollmentId, AdminId, Ct));

        await memberships.Received(1).RemoveEnrollmentBonification(membership.Id, enrollmentId, Arg.Any<CancellationToken>());
        Assert.Equal(NotificationType.EnrollmentBonificationRemoved, PublishedTo(holderUser.Id).Type);
    }

    [Fact]
    public async Task Bonify_AdminIsTheHolder_IsNotNotified()
    {
        var enrollmentId = adult.Enrollments[0].Id;
        memberships.BonifyEnrollment(membership.Id, enrollmentId, holderUser.Id, Arg.Any<CancellationToken>()).Returns(membership);

        Success(await service.BonifyAsync(membership.Id, enrollmentId, holderUser.Id, Ct));

        Assert.Empty(Published());
    }

    public static TheoryData<Exception, string> BonificationErrors => new()
    {
        { new EnrollmentAlreadyBonifiedException(Guid.NewGuid()), "EnrollmentAlreadyBonified" },
        { new EnrollmentNotBonifiedException(Guid.NewGuid()), "EnrollmentNotBonified" },
        { new EnrollmentInvalidStatusException(EnrollmentStatus.Ended), "EnrollmentInvalidStatus" },
    };

    [Theory]
    [MemberData(nameof(BonificationErrors))]
    public async Task Bonify_DomainErrors_AreValidationFailuresWithoutNotifying(Exception exception, string code)
    {
        memberships.BonifyEnrollment(default, default, default, Ct).ThrowsAsyncForAnyArgs(exception);

        AssertFailure(await service.BonifyAsync(membership.Id, Guid.NewGuid(), AdminId, Ct), OperationErrorType.Validation, code);
        Assert.Empty(Published());
    }

    [Fact]
    public async Task ChangeCategory_UnknownEnrollment_ReturnsNotFound() =>
        AssertFailure(
            await service.ChangeCategoryAsync(membership.Id, Guid.NewGuid(), new ChangeEnrollmentCategoryRequest(category.Id), Ct),
            OperationErrorType.NotFound, "MemberNotInMembership");

    [Fact]
    public async Task Responses_AreEnriched()
    {
        var result = Success(await service.EnrollMyMemberAsync(holderUser.Id, minor.Id, new EnrollRequest(category.Id), Ct));

        Assert.Equal("Juana", result.Members[0].FirstName);
        Assert.Equal("Sub 14", result.Members[0].Enrollments[0].CategoryName);
    }

    // --- Listado, conteos y estadísticas ---------------------------------------------------------

    [Fact]
    public async Task Search_ReturnsEnrichedPage()
    {
        EnrollmentSummaryDto row = new(Guid.NewGuid(), membership.Id, holder.Id, holderUser.Id, 7, "", category.SportId, "",
            category.Id, "", EnrollmentStatus.Pending, DateTime.UtcNow);
        memberships.SearchEnrollments(EnrollmentStatus.Pending, category.SportId, 1, 20, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<EnrollmentSummaryDto>([row], 1, 1, 20));

        var page = Success(await service.SearchAsync(EnrollmentStatus.Pending, category.SportId, 1, 20, Ct));

        Assert.Equal(("Juana Pérez", "Hockey", "Sub 14"), (page.Items[0].MemberName, page.Items[0].SportName, page.Items[0].CategoryName));
    }

    [Fact]
    public async Task Export_UsesTheFiltersWithoutPaging_AndCompletesTheNames()
    {
        EnrollmentSummaryDto row = new(Guid.NewGuid(), membership.Id, holder.Id, holderUser.Id, 7, "", category.SportId, "",
            category.Id, "", EnrollmentStatus.Active, DateTime.UtcNow, IsBonified: true);
        memberships.ExportEnrollments(EnrollmentStatus.Active, category.SportId, Members.Application.Services.MembershipsService.MaxExportRows, Arg.Any<CancellationToken>())
            .Returns([row]);

        var rows = Success(await service.ExportAsync(EnrollmentStatus.Active, category.SportId, Ct));

        var exported = Assert.Single(rows);
        Assert.Equal(("Juana Pérez", "Hockey", "Sub 14", true), (exported.MemberName, exported.SportName, exported.CategoryName, exported.IsBonified));
    }

    [Fact]
    public async Task GetCounts_ReturnsRepositoryCounts()
    {
        IReadOnlyList<CategoryEnrollmentCountDto> counts = [new(category.Id, 3, 1)];
        memberships.GetEnrollmentCounts(category.SportId, Arg.Any<CancellationToken>()).Returns(counts);

        Assert.Equal(counts, Success(await service.GetCountsAsync(category.SportId, Ct)));
    }

    [Fact]
    public async Task GetStats_ShowsActiveCatalogAndInactiveOnlyWithLivingEnrollments()
    {
        CategoryCatalogDto Cat(string name, bool isActive = true) =>
            new(Guid.NewGuid(), name, CategoryGender.Female, null, null, isActive);
        var sub14 = Cat("Sub 14");
        var oldInactive = Cat("Vieja");
        var inactiveWithEnrollments = Cat("Intermedia", isActive: false);
        var rugbyCategory = Cat("M15");
        var basketCategory = Cat("U13");
        SportCatalogDto hockey = new(Guid.NewGuid(), "Hockey", true, [sub14, oldInactive with { IsActive = false }, inactiveWithEnrollments]);
        SportCatalogDto rugby = new(Guid.NewGuid(), "Rugby", false, [rugbyCategory]);
        SportCatalogDto basket = new(Guid.NewGuid(), "Básquet", true, [basketCategory]);
        SportCatalogDto tennis = new(Guid.NewGuid(), "Tenis", false, [Cat("Única")]);
        catalog.GetAllSports(Arg.Any<CancellationToken>()).Returns([basket, hockey, rugby, tennis]);
        memberships.GetAllEnrollmentCounts(Arg.Any<CancellationToken>()).Returns(
        [
            new SportCategoryEnrollmentCountDto(hockey.Id, sub14.Id, 3, 1),
            new SportCategoryEnrollmentCountDto(hockey.Id, inactiveWithEnrollments.Id, 1, 0),
            new SportCategoryEnrollmentCountDto(rugby.Id, rugbyCategory.Id, 2, 0),
        ]);

        var stats = Success(await service.GetStatsAsync(Ct));

        Assert.Equal(
            [
                new SportEnrollmentStatsDto(hockey.Id, "Hockey", true, 4, 1,
                [
                    new CategoryEnrollmentStatsDto(sub14.Id, "Sub 14", CategoryGender.Female, true, 3, 1),
                    new CategoryEnrollmentStatsDto(inactiveWithEnrollments.Id, "Intermedia", CategoryGender.Female, false, 1, 0),
                ]),
                // Deporte inactivo con inscripciones: sus categorías cuentan como inactivas
                new SportEnrollmentStatsDto(rugby.Id, "Rugby", false, 2, 0,
                    [new CategoryEnrollmentStatsDto(rugbyCategory.Id, "M15", CategoryGender.Female, false, 2, 0)]),
                new SportEnrollmentStatsDto(basket.Id, "Básquet", true, 0, 0,
                    [new CategoryEnrollmentStatsDto(basketCategory.Id, "U13", CategoryGender.Female, true, 0, 0)]),
            ],
            stats,
            SportStatsComparer.Instance);
    }

    /// <summary>Compara las estadísticas por valor, incluidas sus listas de categorías.</summary>
    private sealed class SportStatsComparer : IEqualityComparer<SportEnrollmentStatsDto>
    {
        public static readonly SportStatsComparer Instance = new();

        public bool Equals(SportEnrollmentStatsDto? x, SportEnrollmentStatsDto? y) =>
            x is not null && y is not null
            && (x.SportId, x.SportName, x.IsActive, x.ActiveCount, x.PendingCount)
                == (y.SportId, y.SportName, y.IsActive, y.ActiveCount, y.PendingCount)
            && x.Categories.SequenceEqual(y.Categories);

        public int GetHashCode(SportEnrollmentStatsDto obj) => obj.SportId.GetHashCode();
    }
}
