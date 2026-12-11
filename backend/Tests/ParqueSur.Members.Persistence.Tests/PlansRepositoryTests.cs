using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Members.Persistence.Exceptions;

namespace ParqueSur.Members.Persistence.Tests;

public class PlansRepositoryTests(MembersDatabaseFixture fixture) : MembersTest(fixture)
{
    [Fact]
    public async Task CreatePlan_PersistsData()
    {
        var created = await Plans(r => r.CreatePlan(
            new CreatePlanRequest("  Individual ", PlanKind.Individual, " Un socio ", IsPublic: false), CancellationToken.None));

        var read = await Plans(r => r.GetPlan(created.Id, CancellationToken.None));

        Assert.Equal(new PlanDto(created.Id, "Individual", PlanKind.Individual, "Un socio", false, false, true, null), read);
    }

    [Fact]
    public async Task CreatePlan_Bonified_PersistsIt()
    {
        var created = await Plans(r => r.CreatePlan(
            new CreatePlanRequest("Secretaría", PlanKind.Individual, null, IsPublic: false, IsBonified: true), CancellationToken.None));

        var read = await Plans(r => r.GetPlan(created.Id, CancellationToken.None));

        Assert.True(read.IsBonified);
        Assert.False(read.IsPublic);
    }

    [Fact]
    public async Task CreatePlan_BonifiedAndPublic_Throws() =>
        await Assert.ThrowsAsync<BonifiedPlanCannotBePublicException>(() => Plans(r => r.CreatePlan(
            new CreatePlanRequest("Secretaría", PlanKind.Individual, null, IsPublic: true, IsBonified: true), CancellationToken.None)));

    [Fact]
    public async Task UpdatePlan_PersistsBonification()
    {
        var plan = await CreatePlan("Secretaría");

        await Plans(r => r.UpdatePlan(plan.Id, new UpdatePlanRequest("Secretaría", null, false, IsBonified: true), CancellationToken.None));

        Assert.True((await Plans(r => r.GetPlan(plan.Id, CancellationToken.None))).IsBonified);
    }

    [Fact]
    public async Task CreatePlan_RepeatedNameIgnoringCase_Throws()
    {
        await CreatePlan("Grupo familiar");

        await Assert.ThrowsAsync<PlanNameAlreadyExistsException>(() => CreatePlan("GRUPO FAMILIAR", PlanKind.Individual));
    }

    [Fact]
    public async Task CreatePlan_InvalidData_ThrowsDomainException() =>
        await Assert.ThrowsAsync<PlanNameMinLengthException>(() =>
            Plans(r => r.CreatePlan(new CreatePlanRequest("A", PlanKind.Family, null, true), CancellationToken.None)));

    [Fact]
    public async Task UpdatePlan_PersistsNameDescriptionAndVisibility()
    {
        var plan = await CreatePlan("Grupo familiar");

        await Plans(r => r.UpdatePlan(plan.Id, new UpdatePlanRequest("Familia", "Titular y su grupo", false), CancellationToken.None));

        var read = await Plans(r => r.GetPlan(plan.Id, CancellationToken.None));
        Assert.Equal(("Familia", "Titular y su grupo", false, PlanKind.Family), (read.Name, read.Description, read.IsPublic, read.Kind));
    }

    [Fact]
    public async Task UpdatePlan_ToAnotherPlanName_Throws()
    {
        await CreatePlan("Grupo familiar");
        var individual = await CreatePlan("Individual", PlanKind.Individual);

        await Assert.ThrowsAsync<PlanNameAlreadyExistsException>(() =>
            Plans(r => r.UpdatePlan(individual.Id, new UpdatePlanRequest("grupo familiar", null, true), CancellationToken.None)));
    }

    [Fact]
    public async Task SetPlanActive_PersistsBothWays()
    {
        var plan = await CreatePlan();

        await Plans(r => r.SetPlanActive(plan.Id, false, CancellationToken.None));
        Assert.False((await Plans(r => r.GetPlan(plan.Id, CancellationToken.None))).IsActive);

        await Plans(r => r.SetPlanActive(plan.Id, true, CancellationToken.None));
        Assert.True((await Plans(r => r.GetPlan(plan.Id, CancellationToken.None))).IsActive);
    }

    [Fact]
    public async Task GetPlans_WithoutIncludeAll_OnlyActiveAndPublic()
    {
        await CreatePlan("Grupo familiar");
        await CreatePlan("Personal bonificado", PlanKind.Individual, isPublic: false, fee: 0);
        var inactive = await CreatePlan("Plan viejo", PlanKind.Individual);
        await Plans(r => r.SetPlanActive(inactive.Id, false, CancellationToken.None));

        var offered = await Plans(r => r.GetPlans(includeAll: false, CancellationToken.None));
        var all = await Plans(r => r.GetPlans(includeAll: true, CancellationToken.None));

        Assert.Equal(["Grupo familiar"], offered.Select(p => p.Name));
        Assert.Equal(3, all.Count);
    }

    [Fact]
    public async Task GetPlans_IndividualBeforeFamilyThenByName()
    {
        await CreatePlan("Alfa familiar", PlanKind.Family);
        await CreatePlan("Zeta individual", PlanKind.Individual);
        await CreatePlan("Beta individual", PlanKind.Individual);

        var plans = await Plans(r => r.GetPlans(includeAll: false, CancellationToken.None));

        Assert.Equal(["Beta individual", "Zeta individual", "Alfa familiar"], plans.Select(p => p.Name));
    }

    [Fact]
    public async Task GetPlan_Unknown_Throws() =>
        await Assert.ThrowsAsync<PlanNotFoundException>(() => Plans(r => r.GetPlan(Guid.NewGuid(), CancellationToken.None)));

    // --- Cuotas ----------------------------------------------------------------------------------

    [Fact]
    public async Task Fees_CurrentFeeAndMostRecentFirst()
    {
        var plan = await CreatePlan(fee: null);
        var first = await Plans(r => r.AddFee(plan.Id, new AddPlanFeeRequest(8000, Today.AddMonths(-2)), CancellationToken.None));
        var current = await Plans(r => r.AddFee(plan.Id, new AddPlanFeeRequest(10000.50m, Today), CancellationToken.None));
        var future = await Plans(r => r.AddFee(plan.Id, new AddPlanFeeRequest(12000, Today.AddMonths(1)), CancellationToken.None));

        Assert.Equal([future, current, first], await Plans(r => r.GetFees(plan.Id, CancellationToken.None)));
        Assert.Equal(current, (await Plans(r => r.GetPlan(plan.Id, CancellationToken.None))).CurrentFee);
    }

    [Fact]
    public async Task AddFee_NotAfterLatest_Throws()
    {
        var plan = await CreatePlan();

        await Assert.ThrowsAsync<PlanFeeValidFromException>(() =>
            Plans(r => r.AddFee(plan.Id, new AddPlanFeeRequest(1, Today.AddMonths(-1)), CancellationToken.None)));
    }

    [Fact]
    public async Task RemoveFee_FutureRemovesAndStartedThrows()
    {
        var plan = await CreatePlan();
        var started = Assert.Single(await Plans(r => r.GetFees(plan.Id, CancellationToken.None)));
        var future = await Plans(r => r.AddFee(plan.Id, new AddPlanFeeRequest(12000, Today.AddDays(1)), CancellationToken.None));

        await Plans(r => r.RemoveFee(plan.Id, future.Id, CancellationToken.None));
        await Assert.ThrowsAsync<PlanFeeNotRemovableException>(() => Plans(r => r.RemoveFee(plan.Id, started.Id, CancellationToken.None)));

        Assert.Equal([started], await Plans(r => r.GetFees(plan.Id, CancellationToken.None)));
    }

    [Fact]
    public async Task RemoveFee_Unknown_Throws()
    {
        var plan = await CreatePlan();

        await Assert.ThrowsAsync<FeeNotFoundException>(() => Plans(r => r.RemoveFee(plan.Id, Guid.NewGuid(), CancellationToken.None)));
    }
}
