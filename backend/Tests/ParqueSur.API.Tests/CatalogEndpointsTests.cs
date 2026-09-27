using System.Net;
using System.Net.Http.Json;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Enums;
using ParqueSur.Sports.Contracts.Dtos;

namespace ParqueSur.API.Tests;

/// <summary>Deportes y planes: altas con 201 + Location, errores como ProblemDetails con <c>code</c>, visibilidad por rol.</summary>
public class CatalogEndpointsTests(ApiFixture fixture) : ApiTest(fixture)
{
    // --- Deportes --------------------------------------------------------------------------------

    [Fact]
    public async Task CreateSport_ReturnsCreatedWithLocation()
    {
        var admin = await SignInAdmin();
        var user = await SignIn("juana@parquesur.test");

        var response = await admin.Client.PostAsJsonAsync("/api/Sports", new CreateSportRequest("Hockey"), Json, Ct);

        var sport = await Read<SportDto>(response, HttpStatusCode.Created);
        Assert.Equal($"/api/Sports/{sport.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal("Hockey", (await Read<SportDto>(await user.Client.GetAsync(response.Headers.Location, Ct))).Name);
    }

    [Fact]
    public async Task CreateSport_RepeatedName_ReturnsConflictWithCode()
    {
        var admin = await SignInAdmin();
        await CreateSport(admin.Client, "Hockey");

        var response = await admin.Client.PostAsJsonAsync("/api/Sports", new CreateSportRequest("HOCKEY"), Json, Ct);

        await Problem(response, HttpStatusCode.Conflict, "SportNameAlreadyExists");
    }

    [Fact]
    public async Task CreateSport_InvalidName_ReturnsBadRequestWithCode()
    {
        var admin = await SignInAdmin();

        var response = await admin.Client.PostAsJsonAsync("/api/Sports", new CreateSportRequest("H"), Json, Ct);

        await Problem(response, HttpStatusCode.BadRequest, "SportNameMinLength");
    }

    [Fact]
    public async Task GetSport_Unknown_ReturnsNotFoundWithCode()
    {
        var user = await SignIn("juana@parquesur.test");

        await Problem(await user.Client.GetAsync($"/api/Sports/{Guid.NewGuid()}", Ct), HttpStatusCode.NotFound, "SportNotFound");
    }

    [Fact]
    public async Task InactiveSport_OnlyVisibleToAdmin()
    {
        var admin = await SignInAdmin();
        var user = await SignIn("juana@parquesur.test");
        var (sport, _) = await CreateSport(admin.Client);
        await Read<SportDto>(await admin.Client.PostAsync($"/api/Sports/{sport.Id}/deactivate", null, Ct));

        Assert.Empty(await Read<List<SportDto>>(await user.Client.GetAsync("/api/Sports", Ct)));
        await Problem(await user.Client.GetAsync($"/api/Sports/{sport.Id}", Ct), HttpStatusCode.NotFound, "SportNotFound");
        Assert.False((await Read<SportDto>(await admin.Client.GetAsync($"/api/Sports/{sport.Id}", Ct))).IsActive);
        Assert.Single(await Read<List<SportDto>>(await admin.Client.GetAsync("/api/Sports?includeInactive=true", Ct)));
    }

    [Fact]
    public async Task Categories_CreateUpdateAndValidate()
    {
        var admin = await SignInAdmin();
        var (sport, category) = await CreateSport(admin.Client);

        var updated = await Read<CategoryDto>(await admin.Client.PutAsJsonAsync(
            $"/api/Sports/{sport.Id}/categories/{category.Id}", new SaveCategoryRequest("Sub 14", CategoryGender.Male, 13, 14), Json, Ct));
        var mixedTooOld = await admin.Client.PostAsJsonAsync(
            $"/api/Sports/{sport.Id}/categories", new SaveCategoryRequest("Mixta", CategoryGender.Mixed, null, 12), Json, Ct);
        var unknown = await admin.Client.PutAsJsonAsync(
            $"/api/Sports/{sport.Id}/categories/{Guid.NewGuid()}", new SaveCategoryRequest("X1", CategoryGender.Male, null, null), Json, Ct);

        Assert.Equal(new CategoryDto(category.Id, "Sub 14", CategoryGender.Male, 13, 14, true), updated);
        await Problem(mixedTooOld, HttpStatusCode.BadRequest, "MixedCategoryMaxAge");
        await Problem(unknown, HttpStatusCode.NotFound, "CategoryNotFound");
    }

    [Fact]
    public async Task Categories_UnknownGender_IsRejectedByModelBinding()
    {
        var admin = await SignInAdmin();
        var (sport, _) = await CreateSport(admin.Client);

        var response = await admin.Client.PostAsJsonAsync(
            $"/api/Sports/{sport.Id}/categories", new { name = "Sub 14", gender = "Otro", minAge = 13, maxAge = 14 }, Json, Ct);

        await Problem(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SportFees_HistoryAndRemoval()
    {
        var admin = await SignInAdmin();
        var (sport, _) = await CreateSport(admin.Client, fee: 1500);
        var future = await Read<SportFeeDto>(
            await admin.Client.PostAsJsonAsync($"/api/Sports/{sport.Id}/fees", new AddSportFeeRequest(2000, Today.AddMonths(1)), Json, Ct),
            HttpStatusCode.Created);
        var fees = await Read<List<SportFeeDto>>(await admin.Client.GetAsync($"/api/Sports/{sport.Id}/fees", Ct));

        await Problem(await admin.Client.DeleteAsync($"/api/Sports/{sport.Id}/fees/{fees[1].Id}", Ct), HttpStatusCode.BadRequest, "SportFeeNotRemovable");
        await AssertStatus(await admin.Client.DeleteAsync($"/api/Sports/{sport.Id}/fees/{future.Id}", Ct), HttpStatusCode.NoContent);
        await Problem(await admin.Client.DeleteAsync($"/api/Sports/{sport.Id}/fees/{future.Id}", Ct), HttpStatusCode.NotFound, "SportFeeNotFound");

        Assert.Equal([future.Id, fees[1].Id], fees.Select(f => f.Id));
        Assert.Equal(1500, (await Read<SportDto>(await admin.Client.GetAsync($"/api/Sports/{sport.Id}", Ct))).CurrentFee?.Amount);
    }

    // --- Planes ----------------------------------------------------------------------------------

    [Fact]
    public async Task CreatePlan_ReturnsCreatedWithLocation()
    {
        var admin = await SignInAdmin();

        var response = await admin.Client.PostAsJsonAsync("/api/Plans", new CreatePlanRequest("Individual", PlanKind.Individual, null, true), Json, Ct);

        var plan = await Read<PlanDto>(response, HttpStatusCode.Created);
        Assert.Equal($"/api/Plans/{plan.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal(plan, await Read<PlanDto>(await admin.Client.GetAsync(response.Headers.Location, Ct)));
    }

    [Fact]
    public async Task Plans_MembersOnlySeeActivePublicOnes()
    {
        var admin = await SignInAdmin();
        var user = await SignIn("juana@parquesur.test");
        await CreatePlan(admin.Client, "Grupo familiar");
        await Read<PlanDto>(await admin.Client.PostAsJsonAsync("/api/Plans", new CreatePlanRequest("Bonificado", PlanKind.Individual, null, false), Json, Ct), HttpStatusCode.Created);
        var old = await CreatePlan(admin.Client, "Viejo", PlanKind.Individual);
        await Read<PlanDto>(await admin.Client.PostAsync($"/api/Plans/{old.Id}/deactivate", null, Ct));

        var offered = await Read<List<PlanDto>>(await user.Client.GetAsync("/api/Plans", Ct));
        var all = await Read<List<PlanDto>>(await admin.Client.GetAsync("/api/Plans?includeAll=true", Ct));

        Assert.Equal(["Grupo familiar"], offered.Select(p => p.Name));
        Assert.Equal(10000, offered[0].CurrentFee?.Amount);
        Assert.Equal(3, all.Count);
    }

    [Fact]
    public async Task Plans_ErrorsCarryTheirCode()
    {
        var admin = await SignInAdmin();
        var plan = await CreatePlan(admin.Client, "Grupo familiar");

        await Problem(
            await admin.Client.PostAsJsonAsync("/api/Plans", new CreatePlanRequest("grupo familiar", PlanKind.Family, null, true), Json, Ct),
            HttpStatusCode.Conflict, "PlanNameAlreadyExists");
        await Problem(await admin.Client.GetAsync($"/api/Plans/{Guid.NewGuid()}", Ct), HttpStatusCode.NotFound, "PlanNotFound");
        await Problem(
            await admin.Client.PostAsJsonAsync($"/api/Plans/{plan.Id}/fees", new AddPlanFeeRequest(-1, Today.AddDays(1)), Json, Ct),
            HttpStatusCode.BadRequest, "PlanFeeAmountNegative");
    }
}
