using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Sports.Application.Services;
using ParqueSur.Sports.Contracts.Dtos;
using ParqueSur.Sports.Contracts.Repositories;
using ParqueSur.Sports.Domain.Exceptions;
using ParqueSur.Sports.Persistence.Exceptions;

namespace ParqueSur.Sports.Application.Tests;

public class SportsServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly Guid SportId = Guid.NewGuid();
    private static readonly Guid CategoryId = Guid.NewGuid();
    private static readonly SportFeeDto Fee = new(Guid.NewGuid(), 1500, new DateOnly(2026, 9, 1));
    private static readonly CategoryDto Category = new(CategoryId, "Sub 14", CategoryGender.Female, 13, 14, true);
    private static readonly SportDto Sport = new(SportId, "Hockey", true, Fee, [Category]);
    private static readonly SaveCategoryRequest CategoryRequest = new("Sub 14", CategoryGender.Female, 13, 14);

    private readonly ISportsRepository repository = Substitute.For<ISportsRepository>();
    private readonly SportsService service;

    public SportsServiceTests()
    {
        service = new SportsService(NullLogger<SportsService>.Instance, repository);
    }

    private static T Success<T>(OperationResult<T> result)
    {
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(OperationErrorType.None, result.ErrorType);
        return result.Value!;
    }

    // --- Delegación ------------------------------------------------------------------------------

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetSports_PassesIncludeInactive(bool includeInactive)
    {
        repository.GetSports(includeInactive, Ct).Returns([Sport]);

        Assert.Equal([Sport], Success(await service.GetSportsAsync(includeInactive, Ct)));
    }

    [Fact]
    public async Task GetSport_ReturnsSport()
    {
        repository.GetSport(SportId, true, Ct).Returns(Sport);

        Assert.Equal(Sport, Success(await service.GetSportAsync(SportId, true, Ct)));
    }

    [Fact]
    public async Task CreateAndUpdateSport_ReturnSport()
    {
        CreateSportRequest create = new("Hockey");
        UpdateSportRequest update = new("Hockey sobre césped");
        repository.CreateSport(create, Ct).Returns(Sport);
        repository.UpdateSport(SportId, update, Ct).Returns(Sport with { Name = update.Name });

        Assert.Equal(Sport, Success(await service.CreateSportAsync(create, Ct)));
        Assert.Equal("Hockey sobre césped", Success(await service.UpdateSportAsync(SportId, update, Ct)).Name);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SetSportActive_PassesFlag(bool isActive)
    {
        repository.SetSportActive(SportId, isActive, Ct).Returns(Sport with { IsActive = isActive });

        Assert.Equal(isActive, Success(await service.SetSportActiveAsync(SportId, isActive, Ct)).IsActive);
    }

    [Fact]
    public async Task Categories_DelegateToRepository()
    {
        repository.AddCategory(SportId, CategoryRequest, Ct).Returns(Category);
        repository.UpdateCategory(SportId, CategoryId, CategoryRequest, Ct).Returns(Category);
        repository.SetCategoryActive(SportId, CategoryId, false, Ct).Returns(Category with { IsActive = false });

        Assert.Equal(Category, Success(await service.AddCategoryAsync(SportId, CategoryRequest, Ct)));
        Assert.Equal(Category, Success(await service.UpdateCategoryAsync(SportId, CategoryId, CategoryRequest, Ct)));
        Assert.False(Success(await service.SetCategoryActiveAsync(SportId, CategoryId, false, Ct)).IsActive);
    }

    [Fact]
    public async Task Fees_DelegateToRepository()
    {
        AddSportFeeRequest request = new(1500, new DateOnly(2026, 9, 1));
        repository.GetFees(SportId, Ct).Returns([Fee]);
        repository.AddFee(SportId, request, Ct).Returns(Fee);

        Assert.Equal([Fee], Success(await service.GetFeesAsync(SportId, Ct)));
        Assert.Equal(Fee, Success(await service.AddFeeAsync(SportId, request, Ct)));
    }

    [Fact]
    public async Task RemoveFee_ReturnsTrue()
    {
        Assert.True(Success(await service.RemoveFeeAsync(SportId, Fee.Id, Ct)));
        await repository.Received(1).RemoveFee(SportId, Fee.Id, Ct);
    }

    // --- Errores ---------------------------------------------------------------------------------

    public static TheoryData<Exception, OperationErrorType, string> Errors => new()
    {
        { new SportNotFoundException(SportId), OperationErrorType.NotFound, "SportNotFound" },
        { new CategoryNotFoundException(CategoryId), OperationErrorType.NotFound, "CategoryNotFound" },
        { new SportNameAlreadyExistsException("Hockey"), OperationErrorType.Conflict, "SportNameAlreadyExists" },
        { new SportsUniqueConstraintException(new Exception("dup")), OperationErrorType.Conflict, "SportsUniqueConstraint" },
        { new SportFeeNotRemovableException(new DateOnly(2026, 9, 1)), OperationErrorType.Validation, "SportFeeNotRemovable" },
        { new CategoryDuplicateException("Sub 14"), OperationErrorType.Validation, "CategoryDuplicate" },
    };

    [Theory]
    [MemberData(nameof(Errors))]
    public async Task Errors_AreTranslatedByBaseClass(Exception exception, OperationErrorType type, string code)
    {
        repository.UpdateSport(SportId, Arg.Any<UpdateSportRequest>(), Ct).ThrowsAsync(exception);

        var result = await service.UpdateSportAsync(SportId, new UpdateSportRequest("Hockey"), Ct);

        Assert.False(result.IsSuccess);
        Assert.Equal((type, code, exception.Message), (result.ErrorType, result.ErrorCode, result.ErrorMessage));
    }

    [Fact]
    public async Task RemoveFee_Error_ReturnsFailure()
    {
        repository.RemoveFee(SportId, Fee.Id, Ct).ThrowsAsync(new SportFeeNotFoundException(Fee.Id));

        var result = await service.RemoveFeeAsync(SportId, Fee.Id, Ct);

        Assert.Equal((false, OperationErrorType.NotFound), (result.IsSuccess, result.ErrorType));
    }

    [Fact]
    public async Task UnexpectedError_Propagates()
    {
        repository.GetSports(false, Ct).ThrowsAsync(new InvalidOperationException("BD caída"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetSportsAsync(false, Ct));
    }
}
