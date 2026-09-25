using Microsoft.AspNetCore.Mvc;
using ParqueSur.Users.Contracts.Dtos;
using ParqueSur.Users.Contracts.Services;

namespace ParqueSur.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController(IUsersService usersService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        var result = await usersService.CreateUserAsync(request, cancellationToken);
        if (!result.IsSuccess)
            return Problem(detail: result.ErrorMessage, statusCode: StatusCodes.Status400BadRequest);

        return StatusCode(StatusCodes.Status201Created, result.Value);
    }
}
