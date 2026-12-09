using System.Diagnostics;
using Domain.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace Web.Api.Infrastructure;

public static class ProblemDetailsMapper
{
    public static int GetStatusCode(ErrorType type) => type.Value switch
    {
        "validation" or "problem" => StatusCodes.Status400BadRequest,
        "unauthorized" => StatusCodes.Status401Unauthorized,
        "forbidden" => StatusCodes.Status403Forbidden,
        "not_found" => StatusCodes.Status404NotFound,
        "conflict" => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError
    };

    public static ProblemDetails Create(Error error, HttpContext context)
    {
        var status = GetStatusCode(error.Type);
        var unexpected = status == StatusCodes.Status500InternalServerError;
        var code = unexpected ? "Server.Unexpected" : error.Code;
        var description = unexpected ? "An unexpected error occurred." : error.Description;
        var section = status switch
        {
            400 => "15.5.1", 401 => "15.5.2", 403 => "15.5.4",
            404 => "15.5.5", 409 => "15.5.10", _ => "15.6.1"
        };
        var details = new ProblemDetails
        {
            Type = $"https://www.rfc-editor.org/rfc/rfc9110#section-{section}",
            Title = ReasonPhrases.GetReasonPhrase(status),
            Status = status,
            Detail = description,
            Instance = context.Request.Path
        };
        details.Extensions["code"] = code;
        details.Extensions["traceId"] = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
        var errors = !unexpected && error is ValidationError validation
            ? validation.Errors : [new Error(code, description, error.Type, error.PropertyName)];
        details.Extensions["errors"] = errors.GroupBy(item => item.PropertyName ?? string.Empty)
            .ToDictionary(group => group.Key,
                group => group.Select(item => new ErrorDetail(item.Code, item.Description)).ToArray());
        return details;
    }

    public static ObjectResult ToResult(Error error) => new ErrorResult(error);

    public sealed record ErrorDetail(string Code, string Description);

    private sealed class ErrorResult(Error error) : ObjectResult(null)
    {
        public override Task ExecuteResultAsync(ActionContext context)
        {
            Value = Create(error, context.HttpContext);
            StatusCode = ((ProblemDetails)Value).Status;
            ContentTypes.Clear();
            ContentTypes.Add("application/problem+json");
            return base.ExecuteResultAsync(context);
        }
    }
}
