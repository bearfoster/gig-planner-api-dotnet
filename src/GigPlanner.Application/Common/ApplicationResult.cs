namespace GigPlanner.Application.Common;

public enum ApplicationErrorType
{
    NotFound,
    Validation,
    Unauthorized,
    BadRequest
}

public sealed record ApplicationError(
    ApplicationErrorType Type,
    string Title,
    string Detail,
    IReadOnlyDictionary<string, string[]>? Errors = null);

#pragma warning disable CA1000 // Generic factories keep call sites strongly typed and concise.
public readonly record struct ApplicationResult<T>(T? Value, ApplicationError? Error)
{
    public bool IsSuccess => Error is null;

    public static ApplicationResult<T> Success(T value) => new(value, null);
    public static ApplicationResult<T> Failure(ApplicationError error) => new(default, error);
}
#pragma warning restore CA1000

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken);
}

public sealed class ApplicationConcurrencyException(string message, Exception innerException)
    : Exception(message, innerException);

public static class CompatibilityData
{
    public static readonly Guid SydneyTenantId = Guid.Parse("77777777-7777-4777-8777-777777777777");
    public static readonly Guid DemoUserId = Guid.Parse("99999999-9999-4999-8999-999999999999");
}
