using Application;
using Application.Extensions;
using AutoMapper;
using Application.Abstractions.Authentication;
using Infrastructure;
using Infrastructure.Database;
using Scalar.AspNetCore;
using Serilog;
using Web.Api;
using Web.Api.Extensions;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;

var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Seed:Auth"))
    throw new InvalidOperationException("Authentication seeding is available only in Development.");

if (builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(builder.Configuration["Jwt:SecretKey"]))
{
    builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Jwt:SecretKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))
    });
}

// Add services to the container.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddControllers();
builder.Services.AddRouting();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services
    .AddPresentation(builder.Configuration)
    .AddApplication(builder.Configuration)
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();
_ = app.Services.GetRequiredService<IOptions<JwtOptions>>().Value;
AutoMapperExtensions.Mapper = app.Services.GetRequiredService<IMapper>();

if (app.Configuration.GetValue<bool>("Seed:Employees"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await EmployeeSeed.SeedAsync(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
}

if (app.Configuration.GetValue<bool>("Seed:Auth"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await AuthSeed.SeedAsync(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(),
        scope.ServiceProvider.GetRequiredService<IPasswordHasher>(),
        app.Configuration["Seed:OmarPassword"], app.Configuration["Seed:AlicePassword"]);
}

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Interface API v1");
    });
    
    app.MapScalarApiReference(opt =>
    {
        opt.Title = "Scalar Example";
        opt.Theme = ScalarTheme.Mars;
        opt.DefaultHttpClient = new(ScalarTarget.Http, ScalarClient.Http11);
    });
}

app.UseHttpsRedirection();

app.UseCors("AllowFrontend");
app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
