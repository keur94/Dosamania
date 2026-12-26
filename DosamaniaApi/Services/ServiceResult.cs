namespace DosamaniaApi.Services;

public class ServiceResult<T>
{
    public bool IsSuccess { get; private init; }
    public bool IsNotFound { get; private init; }
    public bool IsUnauthorized { get; private init; }
    public string? ErrorMessage { get; private init; }
    public T? Data { get; private init; }

    public static ServiceResult<T> Success(T data) =>
        new() { IsSuccess = true, Data = data };

    public static ServiceResult<T> Failure(string errorMessage) =>
        new() { IsSuccess = false, ErrorMessage = errorMessage };

    public static ServiceResult<T> NotFound(string? errorMessage = null) =>
        new() { IsSuccess = false, IsNotFound = true, ErrorMessage = errorMessage };

    public static ServiceResult<T> Unauthorized(string errorMessage) =>
        new() { IsSuccess = false, IsUnauthorized = true, ErrorMessage = errorMessage };
}

public class ServiceResult
{
    public bool IsSuccess { get; private init; }
    public bool IsNotFound { get; private init; }
    public bool IsUnauthorized { get; private init; }
    public string? ErrorMessage { get; private init; }

    public static ServiceResult Success() =>
        new() { IsSuccess = true };

    public static ServiceResult Failure(string errorMessage) =>
        new() { IsSuccess = false, ErrorMessage = errorMessage };

    public static ServiceResult NotFound(string? errorMessage = null) =>
        new() { IsSuccess = false, IsNotFound = true, ErrorMessage = errorMessage };

    public static ServiceResult Unauthorized(string errorMessage) =>
        new() { IsSuccess = false, IsUnauthorized = true, ErrorMessage = errorMessage };
}
