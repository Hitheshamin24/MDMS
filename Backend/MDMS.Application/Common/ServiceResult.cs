namespace MDMS.Application.Common;

public enum ServiceErrorType
{
    None = 0,
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    Forbidden = 4
}

public class ServiceResult
{
    public bool Succeeded { get; protected init; }

    public string? ErrorMessage { get; protected init; }

    public ServiceErrorType ErrorType { get; protected init; }

    public static ServiceResult Success() => new()
    {
        Succeeded = true
    };

    public static ServiceResult Failure(
        string message,
        ServiceErrorType errorType = ServiceErrorType.Validation) => new()
    {
        Succeeded = false,
        ErrorMessage = message,
        ErrorType = errorType
    };
}

public sealed class ServiceResult<T> : ServiceResult
{
    public T? Data { get; private init; }

    public static ServiceResult<T> Success(T data) => new()
    {
        Succeeded = true,
        Data = data
    };

    public new static ServiceResult<T> Failure(
        string message,
        ServiceErrorType errorType = ServiceErrorType.Validation) => new()
    {
        Succeeded = false,
        ErrorMessage = message,
        ErrorType = errorType
    };
}
