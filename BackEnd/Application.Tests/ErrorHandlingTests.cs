using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Application.Abstractions.Behaviors;
using Domain.Common;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging;
using Web.Api;
using Web.Api.Extensions;
using Web.Api.Infrastructure;

internal static class ErrorHandlingTests
{
    public static readonly (string Name, Func<Task> Run)[] Cases =
    [
        ("Errors: Result invariants and Match", ResultContracts),
        ("Errors: every ErrorType maps consistently", StatusMapping),
        ("Errors: sequential validation preserves field errors and short-circuits", SequentialValidation),
        ("Errors: generic validation returns failed Result", GenericValidation),
        ("Errors: valid request reaches handler", ValidRequest),
        ("Errors: validation cancellation propagates", CancelledValidation),
        ("Errors: client cancellation does not return 500", ClientCancellation),
        ("Errors: unrelated cancellation is an unexpected failure", UnrelatedCancellation),
        ("HTTP: production errors and malformed requests use consistent safe responses", HttpResponses)
    ];

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static Task ResultContracts()
    {
        Check(Result.Success().Match(() => 42, _ => 0) == 42, "Non-generic success Match failed");
        Check(Result.Success(42).Match(value => value, _ => 0) == 42, "Generic success Match failed");
        Check(Result.Failure(Error.NullValue).Match(() => false, result => result.IsFailure), "Failure Match failed");
        Check(Result.Failure<int>(Error.NullValue).Match(_ => false, result => result.IsFailure), "Generic failure Match failed");
        Check(Result.Success<string>(null!).IsFailure, "Null success factory did not return failure");
        Throws<ArgumentNullException>(() => new Result(false, null!));
        Throws<ArgumentException>(() => new Result(true, Error.NullValue));
        Throws<ArgumentException>(() => new Result(false, Error.None));
        Throws<ArgumentNullException>(() => new Result<string>(null!, true, Error.None));
        Throws<InvalidOperationException>(() => _ = Result.Failure<int>(Error.NullValue).Value);
        Throws<InvalidOperationException>(() => Result.Success().ToProblemDetails());
        Throws<InvalidOperationException>(() => Result.Success(42).ToProblemDetails());
        return Task.CompletedTask;
    }

    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}");
    }

    private static Task StatusMapping()
    {
        var context = new DefaultHttpContext { TraceIdentifier = "test-trace" };
        context.Request.Path = "/test";
        foreach (var (type, status) in new[]
        {
            (ErrorType.Validation, 400), (ErrorType.Problem, 400), (ErrorType.Unauthorized, 401),
            (ErrorType.Forbidden, 403), (ErrorType.NotFound, 404), (ErrorType.Conflict, 409), (ErrorType.Failure, 500)
        })
        {
            var details = ProblemDetailsMapper.Create(new Error("Test.Code", "Test description", type), context);
            Check(details.Status == status && details.Instance == "/test", "Incorrect status or instance");
            Check(details.Extensions.ContainsKey("traceId") && details.Extensions.ContainsKey("errors"), "Missing common extensions");
            Check(details.Type!.StartsWith("https://www.rfc-editor.org/rfc/rfc9110#section-"), "Missing problem type URI");
            Check(details.Detail == (status == 500 ? "An unexpected error occurred." : "Test description"), "Unsafe or lost description");
            Check((string)details.Extensions["code"]! == (status == 500 ? "Server.Unexpected" : "Test.Code"), "Incorrect error code");
        }
        return Task.CompletedTask;
    }

    private static async Task SequentialValidation()
    {
        var active = 0;
        var order = new List<int>();
        using var cts = new CancellationTokenSource();
        IValidator<ValidationQuery> Validator(int index) => new ProbeValidator<ValidationQuery>(async (_, context, token) =>
        {
            Check(token == cts.Token && ++active == 1, "Validators overlap or cancellation token was lost");
            await Task.Yield();
            context.AddFailure(new ValidationFailure("Email", $"Message {index}") { ErrorCode = $"Email.{index}" });
            order.Add(index);
            active--;
        });
        var behavior = new ValidationBehavior<ValidationQuery, Result>([Validator(1), Validator(2)]);
        var result = await behavior.Handle(new(), () => throw new Exception("Handler must not execute"), cts.Token);
        Check(result.Error is ValidationError && order.SequenceEqual([1, 2]), "Sequential validation failed");
        var error = (ValidationError)result.Error;
        Check(error.Errors.Length == 2 && error.Errors.All(item => item.PropertyName == "Email"), "Lost duplicate field errors");
        Check(error.Errors[0].Code == "Email.1" && error.Errors[1].Description == "Message 2", "Lost validation codes or messages");
        var details = ProblemDetailsMapper.Create(error, new DefaultHttpContext());
        var fields = (Dictionary<string, ProblemDetailsMapper.ErrorDetail[]>)details.Extensions["errors"]!;
        Check(details.Status == 400 && fields["Email"].Length == 2, "Field mapping lost multiple errors");
    }

    private static async Task GenericValidation()
    {
        var validator = new ProbeValidator<GenericValidationQuery>((_, context, _) =>
        {
            context.AddFailure(new ValidationFailure("Name", "Required") { ErrorCode = "Name.Required" });
            return Task.CompletedTask;
        });
        var result = await new ValidationBehavior<GenericValidationQuery, Result<int>>([validator]).Handle(new(),
            () => throw new Exception("Handler must not execute"), default);
        Check(result.IsFailure && result.Error is ValidationError, "Generic failed Result creation failed");
    }

    private static async Task ValidRequest()
    {
        var calls = 0;
        var validator = new ProbeValidator<ValidationQuery>((_, _, _) => Task.CompletedTask);
        var result = await new ValidationBehavior<ValidationQuery, Result>([validator]).Handle(new(),
            () => { calls++; return Task.FromResult(Result.Success()); }, default);
        Check(result.IsSuccess && calls == 1, "Valid request did not execute handler exactly once");
    }

    private static async Task CancelledValidation()
    {
        using var cts = new CancellationTokenSource();
        var validator = new ProbeValidator<ValidationQuery>((_, _, token) =>
        {
            cts.Cancel();
            return Task.FromCanceled(token);
        });
        try
        {
            await new ValidationBehavior<ValidationQuery, Result>([validator]).Handle(new(),
                () => throw new Exception("Handler must not execute"), cts.Token);
        }
        catch (OperationCanceledException) { return; }
        throw new InvalidOperationException("Validation swallowed cancellation");
    }

    private static async Task ClientCancellation()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var context = new DefaultHttpContext { RequestAborted = cts.Token };
        context.Response.Body = new MemoryStream();
        var handled = await new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance)
            .TryHandleAsync(context, new OperationCanceledException(cts.Token), cts.Token);
        Check(handled && context.Response.StatusCode == 499 && context.Response.Body.Length == 0, "Client cancellation treated as server error");
    }

    private static async Task UnrelatedCancellation()
    {
        var services = new ServiceCollection().AddLogging().AddOptions().BuildServiceProvider();
        using (services)
        {
            var context = new DefaultHttpContext { RequestServices = services };
            context.Response.Body = new MemoryStream();
            await new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance)
                .TryHandleAsync(context, new OperationCanceledException("internal timeout"), default);
            Check(context.Response.StatusCode == 500, "Internal cancellation incorrectly classified as client abort");
        }
    }

    private static async Task HttpResponses()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        var logs = new ExceptionLogRecorder();
        builder.Logging.ClearProviders().AddProvider(logs);
        builder.Services.AddPresentation(new ConfigurationBuilder().AddInMemoryCollection(PayrollTestConfiguration.Values).Build());
        builder.Services.AddControllers().AddApplicationPart(typeof(ErrorTestController).Assembly);
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var app = builder.Build();
        app.UseExceptionHandler();
        app.Use((context, next) => context.Request.Path == "/error-tests/middleware"
            ? throw new InvalidOperationException("test-only-sensitive middleware detail") : next(context));
        app.MapControllers();
        await app.StartAsync();
        try
        {
            var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
            using var client = new HttpClient { BaseAddress = new Uri(address) };
            foreach (var (path, status) in new[] { ("missing", 404), ("conflict", 409), ("unexpected", 500), ("database", 500), ("middleware", 500), ("validation", 400) })
            {
                using var response = await client.GetAsync("/error-tests/" + path);
                var json = await AssertProblem(response, status);
                if (path == "validation") Check(json.GetProperty("errors").GetProperty("Email").GetArrayLength() == 2, "HTTP validation lost field errors");
                if (status == 500)
                {
                    var text = json.GetRawText();
                    Check(!text.Contains("test-only-sensitive") && !text.Contains("InvalidOperationException"), "Production response leaked exception details");
                }
            }
            using var malformed = await client.PostAsync("/error-tests/bind", new StringContent("{invalid", Encoding.UTF8, "application/json"));
            var malformedJson = await AssertProblem(malformed, 400);
            Check(!malformedJson.GetRawText().Contains("BytePositionInLine"), "Binding response exposed parser internals");
            using var invalidType = await client.PostAsJsonAsync("/error-tests/bind", new { age = "not-a-number" });
            await AssertProblem(invalidType, 400);
            Check(logs.Exceptions.Count == 3, "Unexpected exceptions were not logged exactly once each");
            Check(logs.Exceptions.All(exception => !exception.ToString().Contains("test-only-sensitive")),
                "Exception diagnostics leaked sensitive values");
        }
        finally { await app.StopAsync(); }
    }

    private static async Task<JsonElement> AssertProblem(HttpResponseMessage response, int status)
    {
        Check((int)response.StatusCode == status, $"HTTP status was {response.StatusCode}, expected {status}");
        Check(response.Content.Headers.ContentType?.MediaType == "application/problem+json", "Incorrect content type");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var json = document.RootElement.Clone();
        foreach (var key in new[] { "type", "title", "status", "detail", "instance", "code", "traceId", "errors" })
            Check(json.TryGetProperty(key, out _), $"Missing {key}");
        Check(json.GetProperty("status").GetInt32() == status && !string.IsNullOrEmpty(json.GetProperty("traceId").GetString()), "Inconsistent status or trace identifier");
        return json;
    }

    private sealed record ValidationQuery : IRequest<Result>;
    private sealed record GenericValidationQuery : IRequest<Result<int>>;
    private sealed class ProbeValidator<T> : AbstractValidator<T>
    {
        public ProbeValidator(Func<T, ValidationContext<T>, CancellationToken, Task> validate) => RuleFor(value => value).CustomAsync(validate);
    }

    private sealed class ExceptionLogRecorder : ILoggerProvider
    {
        public List<Exception> Exceptions { get; } = [];
        public ILogger CreateLogger(string categoryName) => new Recorder(Exceptions);
        public void Dispose() { }
        private sealed class Recorder(List<Exception> exceptions) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (logLevel >= LogLevel.Error && exception is not null) exceptions.Add(exception);
            }
        }
    }
}

[ApiController]
[Route("error-tests")]
public sealed class ErrorTestController : ControllerBase
{
    [HttpGet("missing")]
    public IActionResult Missing() => Result.Failure(Error.NotFound("User.NotFound", "User was not found.")).ToProblemDetails();

    [HttpGet("conflict")]
    public IActionResult ConflictResult() => Result.Failure<int>(Error.Confilct("User.EmailConflict", "Email is already in use.")).ToProblemDetails();

    [HttpGet("unexpected")]
    public IActionResult Unexpected() => throw new InvalidOperationException("test-only-sensitive SQL connection details");

    [HttpGet("database")]
    public IActionResult DatabaseFailure() => throw new Microsoft.EntityFrameworkCore.DbUpdateException("test-only-sensitive database detail");

    [HttpGet("validation")]
    public IActionResult Validation() => Result.Failure(new ValidationError([
        new Error("Email.Required", "Email is required.", ErrorType.Validation, "Email"),
        new Error("Email.Invalid", "Email is invalid.", ErrorType.Validation, "Email")])).ToProblemDetails();

    [HttpPost("bind")]
    public IActionResult Bind([FromBody] BindingInput input) => Ok(input);
    public sealed record BindingInput(int Age);
}
