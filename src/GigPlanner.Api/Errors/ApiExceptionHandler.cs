using GigPlanner.Application.Common;
using Microsoft.AspNetCore.Diagnostics;

namespace GigPlanner.Api.Errors;

public sealed partial class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    private const int ClientClosedRequestStatusCode = 499;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            LogClientCancellation(logger, httpContext.TraceIdentifier);
            httpContext.Response.StatusCode = ClientClosedRequestStatusCode;
            return true;
        }

        var problem = exception switch
        {
            BadHttpRequestException badRequest => new ApiProblem(
                badRequest.StatusCode,
                "Invalid request",
                "The request could not be read."),
            ApplicationConcurrencyException => new ApiProblem(
                StatusCodes.Status409Conflict,
                "Concurrency conflict",
                "The resource changed while the request was being processed. Refresh it and try again."),
            TimeoutException => new ApiProblem(
                StatusCodes.Status503ServiceUnavailable,
                "Service temporarily unavailable",
                "The operation timed out. Please try again."),
            _ => new ApiProblem(
                StatusCodes.Status500InternalServerError,
                "Unexpected server error",
                "An unexpected error occurred while processing the request.")
        };

        if (problem.StatusCode >= StatusCodes.Status500InternalServerError)
        {
            LogUnhandledException(logger, exception, httpContext.TraceIdentifier);
        }
        else
        {
            LogMappedException(logger, exception, httpContext.TraceIdentifier, problem.StatusCode);
        }

        await Results.Problem(
                statusCode: problem.StatusCode,
                title: problem.Title,
                detail: problem.Detail)
            .ExecuteAsync(httpContext);

        return true;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Request {TraceId} was cancelled by the client.")]
    private static partial void LogClientCancellation(ILogger logger, string traceId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception for request {TraceId}.")]
    private static partial void LogUnhandledException(ILogger logger, Exception exception, string traceId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Request {TraceId} failed with status code {StatusCode}.")]
    private static partial void LogMappedException(
        ILogger logger,
        Exception exception,
        string traceId,
        int statusCode);

    private sealed record ApiProblem(int StatusCode, string Title, string Detail);
}
