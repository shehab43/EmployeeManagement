using System.Text;
using Domain.Abstractions.Contracts;
using Infrastructure.Repositorys;
using Application.Abstractions.Authentication;
using Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using System.Diagnostics;
using System.Security.Claims;
using Infrastructure.Database;
using Application.Abstractions.Persistence;
using Application.Abstractions.Pageination;
namespace Infrastructure
{
    public static class DependencyInjection
    {
        public static void AddInfrastructure(this IServiceCollection services, IConfiguration Configuration) =>

            services
                .AddService()
                .AddHttpContextAccessor()
                .AddDataBaseService(Configuration)
                .AddAuthenticationInternal(Configuration);
        

        static IServiceCollection AddService(this IServiceCollection services)
        {
            services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
            services.AddScoped<IEmployeeRepository, EmployeeRepository>();
            services.AddScoped<IDepartmentRepository, DepartmentRepository>();
            services.AddScoped<IPayComponentTypeRepository, PayComponentTypeRepository>();
            services.AddScoped<IEmployeePayComponentRepository, EmployeePayComponentRepository>();
            return services;
        }

        static IServiceCollection AddDataBaseService(this IServiceCollection services , IConfiguration configuration) 
        {
           var connectionString = configuration.GetConnectionString("DefaultConnection");
               services.AddDbContext<ApplicationDbContext>(options =>
                        options.UseSqlServer(connectionString));
               // SQL constraint exceptions can contain employee values even with sensitive logging disabled.
               services.AddLogging(logging => logging
                   .AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.None)
                   .AddFilter("Microsoft.EntityFrameworkCore.Update", LogLevel.None));
               services.AddScoped<ITransactionManager, TransactionManager>();
               services.AddScoped<IPaginationService, PaginationService>();
               return services;
        }

        static IServiceCollection AddAuthenticationInternal(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddOptions<JwtOptions>().Bind(configuration.GetSection(JwtOptions.SectionName))
                .Validate(options => !string.IsNullOrWhiteSpace(options.Issuer)
                    && !string.IsNullOrWhiteSpace(options.Audience)
                    && !string.IsNullOrWhiteSpace(options.SecretKey)
                    && Encoding.UTF8.GetByteCount(options.SecretKey) >= 32
                    && options.ExpirationMinutes > 0,
                    "JWT issuer, audience, signing key (at least 32 bytes), and a positive expiration are required.")
                .ValidateOnStart();

            var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

            services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtOptions.Issuer,
                        ValidAudience = jwtOptions.Audience,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),
                        RoleClaimType = ClaimTypes.Role,
                        NameClaimType = ClaimTypes.NameIdentifier,
                        ClockSkew = TimeSpan.Zero
                    };
                });

            services.AddSingleton<IPasswordHasher, PasswordHasher>();
            services.AddScoped<ITokenProvider, JwtTokenProvider>();
            return services;
        }

    

 
    }
}
