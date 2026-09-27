using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using ParqueSur.API.Extensions;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.API.Tests;

/// <summary>Extensiones de la API, sin levantar el servidor.</summary>
public class ExtensionsTests
{
    // --- ClaimsPrincipalExtensions ---------------------------------------------------------------

    private static ClaimsPrincipal Principal(params Claim[] claims) => new(new ClaimsIdentity(claims, "Bearer"));

    [Fact]
    public void TryGetUserId_ReadsSubClaim()
    {
        var id = Guid.NewGuid();

        Assert.True(Principal(new Claim(JwtRegisteredClaimNames.Sub, id.ToString())).TryGetUserId(out var userId));
        Assert.Equal(id, userId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("no-es-un-guid")]
    public void TryGetUserId_MissingOrInvalid_ReturnsFalse(string? sub)
    {
        var principal = sub is null ? Principal() : Principal(new Claim(JwtRegisteredClaimNames.Sub, sub));

        Assert.False(principal.TryGetUserId(out _));
    }

    [Fact]
    public void TryGetUserId_IgnoresNameIdentifierClaim() =>
        // La API valida con MapInboundClaims = false: el Id viaja en "sub", no en ClaimTypes.NameIdentifier
        Assert.False(Principal(new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())).TryGetUserId(out _));

    // --- OperationResultExtensions.ToProblem -----------------------------------------------------

    private sealed class TestController : ControllerBase;

    private static TestController Controller()
    {
        var services = new ServiceCollection().AddLogging().AddControllers().Services.BuildServiceProvider();
        return new TestController { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = services } } };
    }

    [Theory]
    [InlineData(OperationErrorType.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(OperationErrorType.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(OperationErrorType.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(OperationErrorType.Validation, StatusCodes.Status400BadRequest)]
    [InlineData(OperationErrorType.None, StatusCodes.Status400BadRequest)]
    public void ToProblem_MapsErrorTypeToStatusAndCarriesCode(OperationErrorType type, int status)
    {
        var result = OperationResult<bool>.Failure("Something failed.", type, "SomethingFailed");

        var problem = Assert.IsType<ObjectResult>(Controller().ToProblem(result));

        var details = Assert.IsType<ProblemDetails>(problem.Value);
        Assert.Equal((status, status, "Something failed."), (problem.StatusCode, details.Status, details.Detail));
        Assert.Equal("SomethingFailed", details.Extensions[OperationResultExtensions.ErrorCodeExtension]);
    }

    [Fact]
    public void ToProblem_WithoutCode_HasNoCodeExtension()
    {
        var problem = (ObjectResult)Controller().ToProblem(OperationResult<bool>.Failure("Bad."));

        Assert.DoesNotContain(OperationResultExtensions.ErrorCodeExtension, ((ProblemDetails)problem.Value!).Extensions.Keys);
    }
}
