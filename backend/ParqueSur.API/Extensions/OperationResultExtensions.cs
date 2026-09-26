using Microsoft.AspNetCore.Mvc;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.API.Extensions;

public static class OperationResultExtensions
{
    public const string ErrorCodeExtension = "code";

    /// <summary>
    /// Traduce un resultado fallido a <see cref="ProblemDetails"/>: 404 (NotFound), 409 (Conflict), 403 (Forbidden) o 400.
    /// El <see cref="OperationResult{T}.ErrorCode"/> viaja en la extensión <c>code</c> para que el frontend lo traduzca.
    /// </summary>
    public static IActionResult ToProblem<T>(this ControllerBase controller, OperationResult<T> result)
    {
        var statusCode = result.ErrorType switch
        {
            OperationErrorType.NotFound => StatusCodes.Status404NotFound,
            OperationErrorType.Conflict => StatusCodes.Status409Conflict,
            OperationErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status400BadRequest,
        };

        var problem = controller.Problem(detail: result.ErrorMessage, statusCode: statusCode);
        if (result.ErrorCode is not null && problem is ObjectResult { Value: ProblemDetails details })
            details.Extensions[ErrorCodeExtension] = result.ErrorCode;

        return problem;
    }
}
