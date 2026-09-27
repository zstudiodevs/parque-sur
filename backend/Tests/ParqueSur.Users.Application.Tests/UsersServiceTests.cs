using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Shared.Enums;
using ParqueSur.Users.Application.Services;
using ParqueSur.Users.Contracts.Dtos;
using ParqueSur.Users.Contracts.Repositories;
using ParqueSur.Users.Domain.Exceptions;
using static ParqueSur.Users.Application.Tests.JwtTokenGeneratorTests;

namespace ParqueSur.Users.Application.Tests;

public class UsersServiceTests
{
    private readonly IUsersRepository repository = Substitute.For<IUsersRepository>();
    private readonly UsersService service;

    private static readonly UpdateProfileRequest Request =
        new("Ana", "Gómez", "Calle Falsa 123", "Funes", new DateOnly(1985, 1, 2), Gender.Male, "+5493411234567");

    public UsersServiceTests()
    {
        service = new UsersService(NullLogger<UsersService>.Instance, repository);
    }

    [Fact]
    public async Task UpdateProfile_ReturnsUpdatedUser()
    {
        repository.UpdateProfile(User.Id, Request, Arg.Any<CancellationToken>()).Returns(User);

        var result = await service.UpdateProfileAsync(User.Id, Request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(User, result.Value);
    }

    [Fact]
    public async Task UpdateProfile_InvalidData_ReturnsFailureWithMessage()
    {
        var exception = new FirstNameMinLengthException("A");
        repository.UpdateProfile(User.Id, Request, Arg.Any<CancellationToken>()).ThrowsAsync(exception);

        var result = await service.UpdateProfileAsync(User.Id, Request, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(exception.Message, result.ErrorMessage);
    }
}
