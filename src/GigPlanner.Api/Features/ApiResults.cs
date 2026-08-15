using System.Diagnostics;
using GigPlanner.Application.Common;

namespace GigPlanner.Api.Features;

public static class ApiResults
{
    public static string GetTraceId(HttpContext context)
    {
        if (Activity.Current is { } activity) return activity.TraceId.ToString();

        if (ActivityContext.TryParse(
            context.Request.Headers.TraceParent,
            context.Request.Headers.TraceState,
            out var parent))
        {
            return parent.TraceId.ToString();
        }

        var identifier = context.TraceIdentifier;
        return identifier.Length >= 35 && identifier.StartsWith("00-", StringComparison.Ordinal)
            ? identifier.Substring(3, 32)
            : identifier;
    }

    public static IResult NotFound(string title, string detail) =>
        Results.Problem(statusCode: StatusCodes.Status404NotFound, title: title, detail: detail);

    public static IResult BadRequest(string title, string detail) =>
        Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: title, detail: detail);

    public static IResult Validation(IDictionary<string, string[]> errors) =>
        Results.Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Validation failed",
            detail: "One or more fields are invalid.",
            extensions: new Dictionary<string, object?> { ["errors"] = errors });

    public static IResult FromError(ApplicationError error) => error.Type switch
    {
        ApplicationErrorType.NotFound => NotFound(error.Title, error.Detail),
        ApplicationErrorType.Validation => Results.Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: error.Title,
            detail: error.Detail,
            extensions: new Dictionary<string, object?> { ["errors"] = error.Errors }),
        ApplicationErrorType.Unauthorized => Results.Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: error.Title,
            detail: error.Detail),
        _ => BadRequest(error.Title, error.Detail)
    };
}
