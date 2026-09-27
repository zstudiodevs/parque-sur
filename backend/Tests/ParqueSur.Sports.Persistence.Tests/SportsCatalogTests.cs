using ParqueSur.Shared.Enums;
using ParqueSur.Sports.Contracts.Catalog;

namespace ParqueSur.Sports.Persistence.Tests;

public class SportsCatalogTests(SportsDatabaseFixture fixture) : SportsTest(fixture)
{
    [Fact]
    public async Task GetCategories_NoIds_ReturnsEmpty() =>
        Assert.Empty(await Catalog(c => c.GetCategories([], CancellationToken.None)));

    [Fact]
    public async Task GetCategories_ReturnsRequestedWithSportData()
    {
        var sport = await CreateSport("Hockey");
        var category = await AddCategory(sport.Id, "Sub 14", CategoryGender.Female, 13, 14);
        await AddCategory(sport.Id, "Sub 16", CategoryGender.Female, 15, 16);

        var result = await Catalog(c => c.GetCategories([category.Id, category.Id, Guid.NewGuid()], CancellationToken.None));

        Assert.Equal(
            new CategoryInfoDto(category.Id, sport.Id, "Hockey", "Sub 14", CategoryGender.Female, 13, 14, IsAvailable: true),
            Assert.Single(result));
    }

    [Fact]
    public async Task GetCategories_UnavailableIfSportOrCategoryInactive()
    {
        var hockey = await CreateSport("Hockey");
        var inactiveCategory = await AddCategory(hockey.Id, "Sub 14");
        await Repository(r => r.SetCategoryActive(hockey.Id, inactiveCategory.Id, false, CancellationToken.None));
        var rugby = await CreateSport("Rugby");
        var inInactiveSport = await AddCategory(rugby.Id, "M15", CategoryGender.Male, 14, 15);
        await SetActive(rugby.Id, false);

        var result = await Catalog(c => c.GetCategories([inactiveCategory.Id, inInactiveSport.Id], CancellationToken.None));

        Assert.Equal(2, result.Count);
        Assert.All(result, c => Assert.False(c.IsAvailable));
    }

    [Fact]
    public async Task GetSports_NoIds_ReturnsEmpty() =>
        Assert.Empty(await Catalog(c => c.GetSports([], CancellationToken.None)));

    [Fact]
    public async Task GetSports_ReturnsCurrentFeeIgnoringFutureOnes()
    {
        var hockey = await CreateSport("Hockey");
        await AddFee(hockey.Id, 1000, Today.AddMonths(-1));
        await AddFee(hockey.Id, 1500, Today);
        await AddFee(hockey.Id, 9999, Today.AddDays(1));
        var rugby = await CreateSport("Rugby");
        await AddFee(rugby.Id, 800, Today.AddDays(1));
        await SetActive(rugby.Id, false);

        var result = await Catalog(c => c.GetSports([hockey.Id, rugby.Id, Guid.NewGuid()], CancellationToken.None));

        Assert.Equal(
            [new SportInfoDto(hockey.Id, "Hockey", true, 1500), new SportInfoDto(rugby.Id, "Rugby", false, null)],
            result.OrderBy(s => s.Name));
    }

    [Fact]
    public async Task GetAllSports_IncludesInactiveAndOrders()
    {
        var rugby = await CreateSport("Rugby");
        await SetActive(rugby.Id, false);
        var hockey = await CreateSport("Hockey");
        var primera = await AddCategory(hockey.Id, "Primera", CategoryGender.Female, null, null);
        var sub14 = await AddCategory(hockey.Id, "Sub 14", CategoryGender.Female, 13, 14);
        var mixta = await AddCategory(hockey.Id, "Mixta", CategoryGender.Mixed, null, 10);
        await Repository(r => r.SetCategoryActive(hockey.Id, mixta.Id, false, CancellationToken.None));

        var result = await Catalog(c => c.GetAllSports(CancellationToken.None));

        Assert.Equal(["Hockey", "Rugby"], result.Select(s => s.Name));
        Assert.False(result[1].IsActive);
        Assert.Empty(result[1].Categories);
        Assert.Equal(
            [
                new CategoryCatalogDto(sub14.Id, "Sub 14", CategoryGender.Female, 13, 14, true),
                new CategoryCatalogDto(primera.Id, "Primera", CategoryGender.Female, null, null, true),
                new CategoryCatalogDto(mixta.Id, "Mixta", CategoryGender.Mixed, null, 10, false),
            ],
            result[0].Categories);
    }
}
