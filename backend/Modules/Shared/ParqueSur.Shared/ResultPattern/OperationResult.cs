namespace ParqueSur.Shared.ResultPattern;

public class OperationResult<T>(T? value, bool isSuccess, string? errorMessage)
{
    public T? Value { get; } = value;
    public bool IsSuccess { get; } = isSuccess;
    public string? ErrorMessage { get; } = errorMessage;

    public static OperationResult<T> Success(T value) => new(value, true, null);
    public static OperationResult<T> Failure(string errorMessage) => new(default, false, errorMessage);
}
