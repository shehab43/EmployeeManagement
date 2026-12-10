
using Web.Api.Infrastructure;
using Domain.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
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
