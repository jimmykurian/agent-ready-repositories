namespace WorkItems.Application;

public enum ServiceErrorKind
{
    Validation = 0,
    NotFound = 1,
}

public sealed record ServiceError(ServiceErrorKind Kind, string Message);

/// <summary>
/// Outcome of an application service call: a value or an expected error.
/// </summary>
public sealed class ServiceResult<T>
{
    internal ServiceResult(T? value, ServiceError? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }

    public ServiceError? Error { get; }

    public bool IsSuccess => Error is null;
}

public static class ServiceResult
{
    public static ServiceResult<T> Success<T>(T value) =>
        new(value, error: null);

    public static ServiceResult<T> Validation<T>(string message) =>
        new(default, new ServiceError(ServiceErrorKind.Validation, message));

    public static ServiceResult<T> NotFound<T>(string message) =>
        new(default, new ServiceError(ServiceErrorKind.NotFound, message));
}
