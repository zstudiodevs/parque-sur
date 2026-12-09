using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Shared.ResultPattern;
using ParqueSur.Users.Application.Services;
using ParqueSur.Users.Contracts.Authorization;
using ParqueSur.Users.Contracts.Dtos;
using ParqueSur.Users.Contracts.Repositories;
using ParqueSur.Users.Persistence.Exceptions;

namespace ParqueSur.Users.Application.Tests;

public class StaffServiceTests
{
    private readonly IStaffRepository repository = Substitute.For<IStaffRepository>();
    private readonly StaffService service;

    private static readonly StaffMemberDto Member = new(Guid.NewGuid(), "Juana", "Pérez", "juana@parquesur.test", [Roles.Secretary]);

    public StaffServiceTests()
    {
        service = new StaffService(NullLogger<StaffService>.Instance, repository);
    }

    [Fact]
    public async Task GetStaff_ReturnsTheRepositoryList()
    {
        repository.GetStaff(Arg.Any<CancellationToken>()).Returns([Member]);

        var result = await service.GetStaffAsync(CancellationToken.None);

        Assert.Equal([Member], result.Value);
    }

    [Fact]
    public async Task AssignRole_ReturnsTheMember()
    {
        repository.AssignRole("juana@parquesur.test", Roles.Secretary, Arg.Any<CancellationToken>()).Returns(Member);

        var result = await service.AssignRoleAsync(new AssignStaffRoleRequest("juana@parquesur.test", Roles.Secretary), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(Member, result.Value);
    }

    public static TheoryData<Exception, OperationErrorType, string> AssignErrors => new()
    {
        { new StaffUserNotFoundException("x@parquesur.test"), OperationErrorType.NotFound, "StaffUserNotFound" },
        { new StaffRoleAlreadyAssignedException(Roles.Admin), OperationErrorType.Conflict, "StaffRoleAlreadyAssigned" },
        { new StaffRoleUnknownException("Coach"), OperationErrorType.Validation, "StaffRoleUnknown" },
    };

    [Theory]
    [MemberData(nameof(AssignErrors))]
    public async Task AssignRole_Failure_CarriesTypeAndCode(Exception exception, OperationErrorType type, string code)
    {
        repository.AssignRole(default!, default!, default).ThrowsAsyncForAnyArgs(exception);

        var result = await service.AssignRoleAsync(new AssignStaffRoleRequest("x@parquesur.test", "Coach"), CancellationToken.None);

        Assert.Equal((false, type, code), (result.IsSuccess, result.ErrorType, result.ErrorCode));
    }

    [Fact]
    public async Task RemoveRole_CallsTheRepository()
    {
        var actor = Guid.NewGuid();

        var result = await service.RemoveRoleAsync(actor, Member.UserId, Roles.Secretary, CancellationToken.None);

        Assert.True(result.IsSuccess);
        await repository.Received(1).RemoveRole(actor, Member.UserId, Roles.Secretary, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RemoveRole_OwnAdmin_ReturnsValidationFailure()
    {
        var actor = Guid.NewGuid();
        repository.RemoveRole(actor, actor, Roles.Admin, Arg.Any<CancellationToken>()).ThrowsAsync(new CannotRemoveOwnAdminException(actor));

        var result = await service.RemoveRoleAsync(actor, actor, Roles.Admin, CancellationToken.None);

        Assert.Equal((OperationErrorType.Validation, "CannotRemoveOwnAdmin"), (result.ErrorType, result.ErrorCode));
    }

    [Fact]
    public async Task RemoveRole_UnexpectedException_Propagates()
    {
        repository.RemoveRole(default, default, default!, default).ThrowsAsyncForAnyArgs(new InvalidOperationException());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RemoveRoleAsync(Guid.NewGuid(), Guid.NewGuid(), Roles.Secretary, CancellationToken.None));
    }
}
