
using Web.Api.Infrastructure;
using Domain.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Security.Claims;
using Domain.Abstractions.Contracts;
using Domain.Entities.Employees;
using Web.Api.Configuration;

namespace Web.Api
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddPresentation(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddSingleton<IValidateOptions<PayrollOptions>, PayrollOptionsValidator>();
            services.AddOptions<PayrollOptions>().Bind(configuration.GetSection("Payroll")).ValidateOnStart();
            services.AddSingleton(serviceProvider => serviceProvider.GetRequiredService<IOptions<PayrollOptions>>().Value.ToRules());
            services.AddExceptionHandler<GlobalExceptionHandler>();
            services.AddAuthorization(options =>
            {
                options.AddPolicy("HR", policy => policy.RequireAuthenticatedUser().RequireRole(nameof(EmployeeRole.HR)));
                options.AddPolicy("PayslipAccess", policy => policy.RequireAuthenticatedUser().RequireAssertion(context =>
                {
                    if (context.User.IsInRole(nameof(EmployeeRole.HR))) return true;
                    if (!context.User.IsInRole(nameof(EmployeeRole.Employee)) || context.Resource is not HttpContext http) return false;
                    return Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId)
                        && Guid.TryParse(http.Request.RouteValues["id"]?.ToString(), out var targetId)
                        && actorId == targetId;
                }));
            });
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var idText = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                        var role = context.Principal?.FindFirstValue(ClaimTypes.Role);
                        if (!Guid.TryParse(idText, out var id)) { context.Fail("Invalid identity."); return; }
                        var employee = await context.HttpContext.RequestServices.GetRequiredService<IEmployeeRepository>()
                            .GetByIdAsync(id, context.HttpContext.RequestAborted);
                        if (employee is null || employee.Status != EmployeeStatus.Active || employee.Role.ToString() != role)
                            context.Fail("Employee access is no longer valid.");
                    },
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        context.Response.ContentType = "application/problem+json";
                        await context.Response.WriteAsJsonAsync(ProblemDetailsMapper.Create(AuthErrors.Unauthorized, context.HttpContext));
                    },
                    OnForbidden = async context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        context.Response.ContentType = "application/problem+json";
                        await context.Response.WriteAsJsonAsync(ProblemDetailsMapper.Create(AuthErrors.Forbidden, context.HttpContext));
                    }
                };
            });
            services.AddProblemDetails();
            services.AddControllers().ConfigureApiBehaviorOptions(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var errors = context.ModelState.SelectMany(field => field.Value!.Errors.Select(_ =>
                        new Error("Request.Invalid", "The supplied value is invalid.", ErrorType.Validation, System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(field.Key.StartsWith("$.", StringComparison.Ordinal) ? field.Key[2..] : field.Key)))).ToArray();
                    return ProblemDetailsMapper.ToResult(new ValidationError(errors));
                };
            });

            var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["https://localhost:4200"];
            services.AddCors(options =>
            {
                options.AddPolicy("AllowFrontend", policy =>
                {
                    policy.WithOrigins(allowedOrigins)
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .AllowCredentials();
                });
            });

            return services;
        }
    }
}
