using Microsoft.AspNetCore.Diagnostics;
using Domain.Common;

namespace Web.Api.Infrastructure;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            if (!httpContext.Response.HasStarted) httpContext.Response.StatusCode = 499;
            return true;
        }

        var conflict = global::Infrastructure.Database.EmployeeConstraintErrors.From(exception);
        if (conflict is null)
            logger.LogError(new InvalidOperationException($"Unhandled {exception.GetType().Name}; details redacted."),
            "Unhandled exception for {Method} {Path}; TraceId={TraceId}",
            httpContext.Request.Method, httpContext.Request.Path,
            System.Diagnostics.Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier);

        if (httpContext.Response.HasStarted)
        {
            return false;
        }

        var problemDetails = ProblemDetailsMapper.Create(conflict ?? Error.Failure("Server.Unexpected", "An unexpected error occurred."), httpContext);

        httpContext.Response.StatusCode = problemDetails.Status ?? StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(problemDetails,
            options: null, contentType: "application/problem+json", cancellationToken: cancellationToken);

        return true;
    }
}
