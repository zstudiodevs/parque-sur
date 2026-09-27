using Microsoft.EntityFrameworkCore;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Sports.Contracts.Dtos;
using ParqueSur.Sports.Domain.Exceptions;
using ParqueSur.Sports.Persistence.Exceptions;

namespace ParqueSur.Sports.Persistence.Tests;

public class SportsRepositoryTests(SportsDatabaseFixture fixture) : SportsTest(fixture)
{
    // --- Deportes --------------------------------------------------------------------------------

    [Fact]
    public async Task CreateSport_PersistsTrimmedAndActive()
    {
        var created = await CreateSport("  Hockey  ");

        var read = await Repository(r => r.GetSport(created.Id, includeInactive: false, CancellationToken.None));

        Assert.Equal("Hockey", read.Name);
        Assert.True(read.IsActive);
        Assert.Null(read.CurrentFee);
        Assert.Empty(read.Categories);
    }

    [Theory]
    [InlineData("Hockey")]
    [InlineData("HOCKEY")]
    [InlineData(" hockey ")]
    public async Task CreateSport_RepeatedNameIgnoringCase_Throws(string name)
    {
        await CreateSport("Hockey");

        await Assert.ThrowsAsync<SportNameAlreadyExistsException>(() => CreateSport(name));
    }

    [Fact]
    public async Task CreateSport_InvalidName_ThrowsDomainException() =>
        await Assert.ThrowsAsync<SportNameNullOrEmptyException>(() => CreateSport("  "));

    [Fact]
    public async Task CreateSport_Concurrent_OnlyOneIsSaved()
    {
        var results = await Task.WhenAll(
            Record.ExceptionAsync(() => CreateSport("Rugby")).AsTask(),
            Record.ExceptionAsync(() => CreateSport("Rugby")).AsTask());

        // Uno gana; el otro choca con la validación previa o, si ambos la pasaron, con el índice único (409 igual)
        Assert.Single(results, e => e is null);
        Assert.Single(results, e => e is ConflictException);
        Assert.Equal(1, await Db(db => db.Sports.CountAsync()));
    }

    [Fact]
    public async Task UpdateSport_Renames()
    {
        var sport = await CreateSport("Hockey");

        await Repository(r => r.UpdateSport(sport.Id, new UpdateSportRequest("Hockey sobre césped"), CancellationToken.None));

        var read = await Repository(r => r.GetSport(sport.Id, includeInactive: false, CancellationToken.None));
        Assert.Equal("Hockey sobre césped", read.Name);
    }

    [Fact]
    public async Task UpdateSport_KeepingOwnNameWithOtherCase_Succeeds()
    {
        var sport = await CreateSport("Hockey");

        var updated = await Repository(r => r.UpdateSport(sport.Id, new UpdateSportRequest("HOCKEY"), CancellationToken.None));

        Assert.Equal("HOCKEY", updated.Name);
    }

    [Fact]
    public async Task UpdateSport_ToAnotherSportName_Throws()
    {
        await CreateSport("Hockey");
        var basketball = await CreateSport("Básquet");

        await Assert.ThrowsAsync<SportNameAlreadyExistsException>(() =>
            Repository(r => r.UpdateSport(basketball.Id, new UpdateSportRequest("hockey"), CancellationToken.None)));
    }

    [Fact]
    public async Task UpdateSport_Unknown_Throws() =>
        await Assert.ThrowsAsync<SportNotFoundException>(() =>
            Repository(r => r.UpdateSport(Guid.NewGuid(), new UpdateSportRequest("Hockey"), CancellationToken.None)));

    [Fact]
    public async Task SetSportActive_PersistsBothWays()
    {
        var sport = await CreateSport();

        Assert.False((await SetActive(sport.Id, false)).IsActive);
        Assert.False((await Repository(r => r.GetSport(sport.Id, includeInactive: true, CancellationToken.None))).IsActive);

        Assert.True((await SetActive(sport.Id, true)).IsActive);
        Assert.True((await Repository(r => r.GetSport(sport.Id, includeInactive: false, CancellationToken.None))).IsActive);
    }

    [Fact]
    public async Task GetSport_Inactive_OnlyWithIncludeInactive()
    {
        var sport = await CreateSport();
        await SetActive(sport.Id, false);

        await Assert.ThrowsAsync<SportNotFoundException>(() =>
            Repository(r => r.GetSport(sport.Id, includeInactive: false, CancellationToken.None)));
        Assert.Equal(sport.Id, (await Repository(r => r.GetSport(sport.Id, includeInactive: true, CancellationToken.None))).Id);
    }

    [Fact]
    public async Task GetSport_Unknown_Throws() =>
        await Assert.ThrowsAsync<SportNotFoundException>(() =>
            Repository(r => r.GetSport(Guid.NewGuid(), includeInactive: true, CancellationToken.None)));

    [Fact]
    public async Task GetSports_OrderedByNameAndFilteredByActive()
    {
        await CreateSport("Rugby");
        await CreateSport("Básquet");
        var inactive = await CreateSport("Hockey");
        await SetActive(inactive.Id, false);

        var active = await Repository(r => r.GetSports(includeInactive: false, CancellationToken.None));
        var all = await Repository(r => r.GetSports(includeInactive: true, CancellationToken.None));

        Assert.Equal(["Básquet", "Rugby"], active.Select(s => s.Name));
        Assert.Equal(["Básquet", "Hockey", "Rugby"], all.Select(s => s.Name));
    }

    [Fact]
    public async Task GetSports_InactiveCategoriesOnlyWithIncludeInactive()
    {
        var sport = await CreateSport();
        await AddCategory(sport.Id, "Sub 14");
        var inactive = await AddCategory(sport.Id, "Sub 16", minAge: 15, maxAge: 16);
        await Repository(r => r.SetCategoryActive(sport.Id, inactive.Id, false, CancellationToken.None));

        var publicView = Assert.Single(await Repository(r => r.GetSports(includeInactive: false, CancellationToken.None)));
        var adminView = Assert.Single(await Repository(r => r.GetSports(includeInactive: true, CancellationToken.None)));

        Assert.Equal(["Sub 14"], publicView.Categories.Select(c => c.Name));
        Assert.Equal(["Sub 14", "Sub 16"], adminView.Categories.Select(c => c.Name));
    }

    [Fact]
    public async Task GetSports_ShowsCurrentFee()
    {
        var sport = await CreateSport();
        await AddFee(sport.Id, 1000, Today.AddMonths(-1));
        var current = await AddFee(sport.Id, 1500, Today);
        await AddFee(sport.Id, 2000, Today.AddMonths(1));

        var read = Assert.Single(await Repository(r => r.GetSports(includeInactive: false, CancellationToken.None)));

        Assert.Equal(current, read.CurrentFee);
    }

    // --- Categorías ------------------------------------------------------------------------------

    [Fact]
    public async Task AddCategory_PersistsAsNewChild()
    {
        var sport = await CreateSport();

        var category = await AddCategory(sport.Id, "Sub 10 mixta", CategoryGender.Mixed, null, 10);

        var read = await Repository(r => r.GetSport(sport.Id, includeInactive: false, CancellationToken.None));
        Assert.Equal(category, Assert.Single(read.Categories));
        Assert.Equal(new CategoryDto(category.Id, "Sub 10 mixta", CategoryGender.Mixed, null, 10, true), category);
    }

    [Fact]
    public async Task AddCategory_Duplicate_ThrowsAndSavesNothing()
    {
        var sport = await CreateSport();
        await AddCategory(sport.Id, "Sub 14");

        await Assert.ThrowsAsync<CategoryDuplicateException>(() => AddCategory(sport.Id, "SUB 14"));

        Assert.Equal(1, await Db(db => db.Sports.SelectMany(s => s.Categories).CountAsync()));
    }

    [Fact]
    public async Task AddCategory_UnknownSport_Throws() =>
        await Assert.ThrowsAsync<SportNotFoundException>(() => AddCategory(Guid.NewGuid()));

    [Fact]
    public async Task UpdateCategory_PersistsNewRule()
    {
        var sport = await CreateSport();
        var category = await AddCategory(sport.Id, "Sub 14");

        await Repository(r => r.UpdateCategory(
            sport.Id, category.Id, new SaveCategoryRequest("Sub 15", CategoryGender.Male, 14, 15), CancellationToken.None));

        var read = Assert.Single((await Repository(r => r.GetSport(sport.Id, false, CancellationToken.None))).Categories);
        Assert.Equal(new CategoryDto(category.Id, "Sub 15", CategoryGender.Male, 14, 15, true), read);
    }

    [Fact]
    public async Task UpdateCategory_Unknown_Throws()
    {
        var sport = await CreateSport();

        await Assert.ThrowsAsync<CategoryNotFoundException>(() => Repository(r => r.UpdateCategory(
            sport.Id, Guid.NewGuid(), new SaveCategoryRequest("Sub 15", CategoryGender.Male, 14, 15), CancellationToken.None)));
    }

    [Fact]
    public async Task SetCategoryActive_PersistsAndUnknownThrows()
    {
        var sport = await CreateSport();
        var category = await AddCategory(sport.Id);

        var deactivated = await Repository(r => r.SetCategoryActive(sport.Id, category.Id, false, CancellationToken.None));

        Assert.False(deactivated.IsActive);
        Assert.False(Assert.Single((await Repository(r => r.GetSport(sport.Id, true, CancellationToken.None))).Categories).IsActive);
        await Assert.ThrowsAsync<CategoryNotFoundException>(() =>
            Repository(r => r.SetCategoryActive(sport.Id, Guid.NewGuid(), true, CancellationToken.None)));
    }

    [Fact]
    public async Task Categories_OrderedByGenderMinAgeWithNullLastAndName()
    {
        var sport = await CreateSport();
        await AddCategory(sport.Id, "Primera", CategoryGender.Female, null, null);
        await AddCategory(sport.Id, "Sub 16", CategoryGender.Female, 15, 16);
        await AddCategory(sport.Id, "Intermedia", CategoryGender.Female, 15, 18);
        await AddCategory(sport.Id, "Mixta", CategoryGender.Mixed, null, 10);
        await AddCategory(sport.Id, "Sub 14", CategoryGender.Male, 13, 14);

        var read = await Repository(r => r.GetSport(sport.Id, false, CancellationToken.None));

        Assert.Equal(["Sub 14", "Intermedia", "Sub 16", "Primera", "Mixta"], read.Categories.Select(c => c.Name));
    }

    // --- Aranceles -------------------------------------------------------------------------------

    [Fact]
    public async Task GetFees_MostRecentFirst()
    {
        var sport = await CreateSport();
        var first = await AddFee(sport.Id, 1000, Today.AddMonths(-2));
        var second = await AddFee(sport.Id, 1500.50m, Today);
        var third = await AddFee(sport.Id, 2000, Today.AddMonths(1));

        var fees = await Repository(r => r.GetFees(sport.Id, CancellationToken.None));

        Assert.Equal([third, second, first], fees);
    }

    [Fact]
    public async Task AddFee_NotAfterLatest_Throws()
    {
        var sport = await CreateSport();
        await AddFee(sport.Id, 1000, Today);

        await Assert.ThrowsAsync<SportFeeValidFromException>(() => AddFee(sport.Id, 1200, Today));
    }

    [Fact]
    public async Task RemoveFee_Future_Removes()
    {
        var sport = await CreateSport();
        var current = await AddFee(sport.Id, 1000, Today);
        var future = await AddFee(sport.Id, 1500, Today.AddDays(1));

        await Repository(r => r.RemoveFee(sport.Id, future.Id, CancellationToken.None));

        Assert.Equal([current], await Repository(r => r.GetFees(sport.Id, CancellationToken.None)));
    }

    [Fact]
    public async Task RemoveFee_AlreadyStarted_Throws()
    {
        var sport = await CreateSport();
        var fee = await AddFee(sport.Id, 1000, Today);

        await Assert.ThrowsAsync<SportFeeNotRemovableException>(() =>
            Repository(r => r.RemoveFee(sport.Id, fee.Id, CancellationToken.None)));
        Assert.Single(await Repository(r => r.GetFees(sport.Id, CancellationToken.None)));
    }

    [Fact]
    public async Task RemoveFee_Unknown_Throws()
    {
        var sport = await CreateSport();

        await Assert.ThrowsAsync<SportFeeNotFoundException>(() =>
            Repository(r => r.RemoveFee(sport.Id, Guid.NewGuid(), CancellationToken.None)));
    }

    [Fact]
    public async Task GetFees_UnknownSport_Throws() =>
        await Assert.ThrowsAsync<SportNotFoundException>(() => Repository(r => r.GetFees(Guid.NewGuid(), CancellationToken.None)));
}
