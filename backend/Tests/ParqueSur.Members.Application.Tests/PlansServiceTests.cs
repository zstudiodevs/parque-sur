using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Members.Domain.Exceptions;
using ParqueSur.Members.Persistence.Exceptions;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Members.Application.Tests;

public class PlansServiceTests : MembersServiceTest
{
    private static readonly PlanFeeDto Fee = new(Guid.NewGuid(), 10000, new DateOnly(2026, 9, 1));
    private static readonly PlanDto Plan = new(Guid.NewGuid(), "Grupo familiar", PlanKind.Family, null, true, false, true, Fee);

    private readonly IPlansService service;

    public PlansServiceTests()
    {
        service = PlansService();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetPlans_PassesIncludeAll(bool includeAll)
    {
        plans.GetPlans(includeAll, Arg.Any<CancellationToken>()).Returns([Plan]);

        Assert.Equal([Plan], Success(await service.GetPlansAsync(includeAll, Ct)));
    }

    [Fact]
    public async Task PlanOperations_DelegateToRepository()
    {
        CreatePlanRequest create = new("Grupo familiar", PlanKind.Family, null, true);
        UpdatePlanRequest update = new("Familia", null, false);
        plans.GetPlan(Plan.Id, Arg.Any<CancellationToken>()).Returns(Plan);
        plans.CreatePlan(create, Arg.Any<CancellationToken>()).Returns(Plan);
        plans.UpdatePlan(Plan.Id, update, Arg.Any<CancellationToken>()).Returns(Plan with { Name = "Familia", IsPublic = false });
        plans.SetPlanActive(Plan.Id, false, Arg.Any<CancellationToken>()).Returns(Plan with { IsActive = false });

        Assert.Equal(Plan, Success(await service.GetPlanAsync(Plan.Id, Ct)));
        Assert.Equal(Plan, Success(await service.CreatePlanAsync(create, Ct)));
        Assert.Equal("Familia", Success(await service.UpdatePlanAsync(Plan.Id, update, Ct)).Name);
        Assert.False(Success(await service.SetPlanActiveAsync(Plan.Id, false, Ct)).IsActive);
    }

    [Fact]
    public async Task FeeOperations_DelegateToRepository()
    {
        AddPlanFeeRequest request = new(10000, new DateOnly(2026, 9, 1));
        plans.GetFees(Plan.Id, Arg.Any<CancellationToken>()).Returns([Fee]);
        plans.AddFee(Plan.Id, request, Arg.Any<CancellationToken>()).Returns(Fee);

        Assert.Equal([Fee], Success(await service.GetFeesAsync(Plan.Id, Ct)));
        Assert.Equal(Fee, Success(await service.AddFeeAsync(Plan.Id, request, Ct)));
        Assert.True(Success(await service.RemoveFeeAsync(Plan.Id, Fee.Id, Ct)));
        await plans.Received(1).RemoveFee(Plan.Id, Fee.Id, Arg.Any<CancellationToken>());
    }

    public static TheoryData<Exception, OperationErrorType, string> Errors => new()
    {
        { new PlanNotFoundException(Guid.NewGuid()), OperationErrorType.NotFound, "PlanNotFound" },
        { new FeeNotFoundException(Guid.NewGuid()), OperationErrorType.NotFound, "FeeNotFound" },
        { new PlanNameAlreadyExistsException("Grupo familiar"), OperationErrorType.Conflict, "PlanNameAlreadyExists" },
        { new PlanFeeNotRemovableException(new DateOnly(2026, 9, 1)), OperationErrorType.Validation, "PlanFeeNotRemovable" },
        { new PlanNameMinLengthException("A"), OperationErrorType.Validation, "PlanNameMinLength" },
        { new BonifiedPlanCannotBePublicException(true), OperationErrorType.Validation, "BonifiedPlanCannotBePublic" },
    };

    [Theory]
    [MemberData(nameof(Errors))]
    public async Task Errors_AreTranslatedByBaseClass(Exception exception, OperationErrorType type, string code)
    {
        plans.RemoveFee(Plan.Id, Fee.Id, Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        AssertFailure(await service.RemoveFeeAsync(Plan.Id, Fee.Id, Ct), type, code);
    }

    [Fact]
    public async Task UnexpectedError_Propagates()
    {
        plans.GetPlans(true, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("BD caída"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetPlansAsync(true, Ct));
    }
}
