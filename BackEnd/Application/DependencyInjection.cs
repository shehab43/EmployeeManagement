using Application.Abstractions.Behaviors;
using Application.Extensions;
using AutoMapper;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;


namespace Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration Configuration) =>
            services
            .AddMediatRservices()
            .AddSFluentValidationservices()
            .AddAutoMapperServices()
            .RegisterService();

        static IServiceCollection AddMediatRservices(this IServiceCollection services)
        {
            services.AddMediatR(Assembly.GetExecutingAssembly());
            return services;

        }
        static IServiceCollection AddSFluentValidationservices(this IServiceCollection services)
        {
            services
             .AddValidatorsFromAssembly(Assembly.GetExecutingAssembly(), includeInternalTypes: true);

            return services;
        }

        static IServiceCollection AddAutoMapperServices(this IServiceCollection services)
        {
            services.AddAutoMapper(cfg => cfg.AddMaps(Assembly.GetExecutingAssembly()));
            return services;
        }
        static IServiceCollection RegisterService(this IServiceCollection services) 
        {
            services.AddSingleton(TimeProvider.System);
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));
            return services;
        }
    };
}
