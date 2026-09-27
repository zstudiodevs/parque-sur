using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Shared.Tests;

public class OperationResultTests
{
    private class SampleNotFoundException() : NotFoundException("not found");
    private class SampleConflictException() : ConflictException("conflict");
    private class SampleForbiddenException() : ForbiddenException("forbidden");
    private class SampleDomainException() : DomainException("invalid");
    private class SamplePersistenceException() : PersistenceException("failed");
    private class SampleError() : DomainException("no suffix");

    [Fact]
    public void Success_HasValueAndNoError()
    {
        var result = OperationResult<int>.Success(42);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
        Assert.Equal(OperationErrorType.None, result.ErrorType);
        Assert.Null(result.ErrorMessage);
        Assert.Null(result.ErrorCode);
    }

    [Fact]
    public void Failure_WithMessage_DefaultsToValidation()
    {
        var result = OperationResult<int>.Failure("bad");

        Assert.False(result.IsSuccess);
        Assert.Equal("bad", result.ErrorMessage);
        Assert.Equal(OperationErrorType.Validation, result.ErrorType);
        Assert.Null(result.ErrorCode);
    }

    public static TheoryData<Exception, OperationErrorType, string> ExceptionCases => new()
    {
        { new SampleNotFoundException(), OperationErrorType.NotFound, "SampleNotFound" },
        { new SampleConflictException(), OperationErrorType.Conflict, "SampleConflict" },
        { new SampleForbiddenException(), OperationErrorType.Forbidden, "SampleForbidden" },
        { new SampleDomainException(), OperationErrorType.Validation, "SampleDomain" },
        { new SamplePersistenceException(), OperationErrorType.Validation, "SamplePersistence" },
    };

    [Theory]
    [MemberData(nameof(ExceptionCases))]
    public void Failure_WithException_DeducesTypeAndCode(Exception exception, OperationErrorType type, string code)
    {
        var result = OperationResult<bool>.Failure(exception);

        Assert.False(result.IsSuccess);
        Assert.Equal(type, result.ErrorType);
        Assert.Equal(code, result.ErrorCode);
        Assert.Equal(exception.Message, result.ErrorMessage);
    }

    [Fact]
    public void Failure_WithExceptionWithoutSuffix_KeepsFullName()
    {
        var result = OperationResult<bool>.Failure(new SampleError());

        Assert.Equal(nameof(SampleError), result.ErrorCode);
    }
}
