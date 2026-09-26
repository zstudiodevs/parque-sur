using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Shared.ResultPattern;

public class OperationResult<T>(T? value, bool isSuccess, string? errorMessage, OperationErrorType errorType, string? errorCode)
{
    public T? Value { get; } = value;
    public bool IsSuccess { get; } = isSuccess;
    public string? ErrorMessage { get; } = errorMessage;
    public OperationErrorType ErrorType { get; } = errorType;
    /// <summary>Identificador estable del error (nombre de la excepción sin el sufijo) para que el cliente lo traduzca.</summary>
    public string? ErrorCode { get; } = errorCode;

    public static OperationResult<T> Success(T value) => new(value, true, null, OperationErrorType.None, null);
    public static OperationResult<T> Failure(string errorMessage, OperationErrorType errorType = OperationErrorType.Validation, string? errorCode = null) =>
        new(default, false, errorMessage, errorType, errorCode);

    /// <summary>Fallo a partir de una excepción de dominio o persistencia: el tipo se deduce de su clase base.</summary>
    public static OperationResult<T> Failure(Exception exception)
    {
        var errorType = exception switch
        {
            NotFoundException => OperationErrorType.NotFound,
            ConflictException => OperationErrorType.Conflict,
            ForbiddenException => OperationErrorType.Forbidden,
            _ => OperationErrorType.Validation,
        };
        var errorCode = exception.GetType().Name;
        if (errorCode.EndsWith(nameof(Exception), StringComparison.Ordinal))
            errorCode = errorCode[..^nameof(Exception).Length];

        return Failure(exception.Message, errorType, errorCode);
    }
}
