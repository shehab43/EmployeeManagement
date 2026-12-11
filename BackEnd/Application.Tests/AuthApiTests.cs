using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Application;
using Application.Abstractions.Authentication;
using Domain.Entities.Employees;
using Infrastructure;
using Infrastructure.Database;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Web.Api;
using Web.Api.Controllers;

internal static class AuthApiTests
{
    public static readonly (string Name, Func<Task> Run)[] Cases =
    [
        ("HTTP login validates fields and returns uniform credential failures", Login),
        ("HTTP authorization enforces current identity, role and payslip ownership", Authorization),
        ("JWT settings reject an unusable signing key and lifetime", JwtConfiguration)
    ];

    private static async Task Login()
    {
        await WithApp(async (app, client, omarPassword, alicePassword) =>
        {
            using var invalid = await client.PostAsJsonAsync("/auth/login", new { email = "bad", password = "" });
            Check(invalid.StatusCode == HttpStatusCode.BadRequest);
            using var invalidBody = JsonDocument.Parse(await invalid.Content.ReadAsStringAsync());
            Check(invalidBody.RootElement.GetProperty("errors").TryGetProperty("email", out _));
            Check(invalidBody.RootElement.GetProperty("errors").TryGetProperty("password", out _));

            var unknown = await DeniedLogin(client, "missing@example.test", "wrong-password");
            var wrong = await DeniedLogin(client, "alice.morgan@example.test", "wrong-password");
            var noCredentials = await DeniedLogin(client, "uncredentialed@example.test", "wrong-password");
            var inactive = await DeniedLogin(client, "maya.patel@example.test", "wrong-password");
            Check(unknown == wrong && wrong == noCredentials && noCredentials == inactive && unknown == "Auth.InvalidCredentials");

            using var omar = await client.PostAsJsonAsync("/auth/login", new { email = "omar.hassan@example.test", password = omarPassword });
            Check(omar.StatusCode == HttpStatusCode.OK);
            using var omarBody = JsonDocument.Parse(await omar.Content.ReadAsStringAsync());
            Check(omarBody.RootElement.GetProperty("role").GetString() == "HR");
            Check(omarBody.RootElement.GetProperty("employeeId").GetGuid() == Guid.Parse("10000000-0000-0000-0000-000000000002"));
            Check(omarBody.RootElement.GetProperty("accessToken").GetString() is { Length: > 100 });
            Check(omarBody.RootElement.GetProperty("expiresAt").GetDateTimeOffset() > DateTimeOffset.UtcNow);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", omarBody.RootElement.GetProperty("accessToken").GetString());
            using var employeeDetail = await client.GetAsync("/employees/10000000-0000-0000-0000-000000000001");
            Check(employeeDetail.StatusCode == HttpStatusCode.OK);
            using var detailBody = JsonDocument.Parse(await employeeDetail.Content.ReadAsStringAsync());
            Check(!detailBody.RootElement.TryGetProperty("passwordHash", out _) && !detailBody.RootElement.TryGetProperty("role", out _),
                "Employee detail disclosed authentication properties");
            using var alice = await client.PostAsJsonAsync("/auth/login", new { email = "alice.morgan@example.test", password = alicePassword });
            Check(alice.StatusCode == HttpStatusCode.OK);
            using var aliceBody = JsonDocument.Parse(await alice.Content.ReadAsStringAsync());
            Check(aliceBody.RootElement.GetProperty("role").GetString() == "Employee");

            await SetStatus(app, EmployeeStatus.Inactive);
            Check(await DeniedLogin(client, "alice.morgan@example.test", alicePassword) == unknown);
            await SetStatus(app, EmployeeStatus.Active);
            await DeleteAlice(app);
            Check(await DeniedLogin(client, "alice.morgan@example.test", alicePassword) == unknown);
        });
    }

    private static async Task Authorization()
    {
        await WithApp(async (app, client, omarPassword, alicePassword) =>
        {
            const string own = "/employees/10000000-0000-0000-0000-000000000001/payslip?month=2024-01";
            const string other = "/employees/10000000-0000-0000-0000-000000000002/payslip?month=2024-01";
            using var anonymous = await client.GetAsync("/employees");
            Check(anonymous.StatusCode == HttpStatusCode.Unauthorized);
            using var anonymousBody = JsonDocument.Parse(await anonymous.Content.ReadAsStringAsync());
            Check(anonymousBody.RootElement.GetProperty("code").GetString() == "Auth.Unauthorized");

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalid.token.value");
            using var invalid = await client.GetAsync("/employees");
            Check(invalid.StatusCode == HttpStatusCode.Unauthorized);

            var expiredJwt = new JwtSecurityToken("AuthTests", "AuthTests",
                [new Claim(ClaimTypes.NameIdentifier, "10000000-0000-0000-0000-000000000001"), new Claim(ClaimTypes.Role, "Employee")],
                notBefore: DateTime.UtcNow.AddHours(-2), expires: DateTime.UtcNow.AddHours(-1),
                signingCredentials: new SigningCredentials(new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes("a-test-signing-key-with-at-least-32-characters")), SecurityAlgorithms.HmacSha256));
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(expiredJwt));
            using var expired = await client.GetAsync("/employees");
            Check(expired.StatusCode == HttpStatusCode.Unauthorized, "Expired JWT was accepted");

            var aliceToken = await Token(client, "alice.morgan@example.test", alicePassword);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", aliceToken);
            using var ownResponse = await client.GetAsync(own);
            Check(ownResponse.StatusCode == HttpStatusCode.OK, "Employee cannot read own payslip");
            using var otherResponse = await client.GetAsync(other);
            Check(otherResponse.StatusCode == HttpStatusCode.Forbidden, "Employee accessed another payslip");
            using var absentResponse = await client.GetAsync($"/employees/{Guid.NewGuid()}/payslip?month=2024-01");
            Check(absentResponse.StatusCode == HttpStatusCode.Forbidden, "Ownership mismatch loaded an unknown employee");
            using var listResponse = await client.GetAsync("/employees");
            Check(listResponse.StatusCode == HttpStatusCode.Forbidden);
            using var catalogResponse = await client.GetAsync("/departments");
            Check(catalogResponse.StatusCode == HttpStatusCode.Forbidden);
            using var forbiddenBody = JsonDocument.Parse(await catalogResponse.Content.ReadAsStringAsync());
            Check(forbiddenBody.RootElement.GetProperty("code").GetString() == "Auth.Forbidden");

            await SetRole(app, EmployeeRole.HR);
            using var staleRole = await client.GetAsync(own);
            Check(staleRole.StatusCode == HttpStatusCode.Unauthorized, "Stale role token remained valid");
            await SetRole(app, EmployeeRole.Employee);
            await SetStatus(app, EmployeeStatus.Inactive);
            using var inactive = await client.GetAsync(own);
            Check(inactive.StatusCode == HttpStatusCode.Unauthorized, "Inactive identity remained valid");
            await SetStatus(app, EmployeeStatus.Active);
            await DeleteAlice(app);
            using var deleted = await client.GetAsync(own);
            Check(deleted.StatusCode == HttpStatusCode.Unauthorized, "Soft-deleted identity remained valid");

            var omarToken = await Token(client, "omar.hassan@example.test", omarPassword);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", omarToken);
            using var hrList = await client.GetAsync("/employees");
            Check(hrList.StatusCode == HttpStatusCode.OK, "HR cannot browse employees");
            using var hrCatalog = await client.GetAsync("/pay-component-types");
            Check(hrCatalog.StatusCode == HttpStatusCode.OK, "HR cannot browse catalogs");
        });
    }

    private static Task JwtConfiguration()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "AuthTests", ["Jwt:Audience"] = "AuthTests",
            ["Jwt:SecretKey"] = "short", ["Jwt:ExpirationMinutes"] = "0"
        }).Build();
        var services = new ServiceCollection();
        services.AddInfrastructure(configuration);
        using var provider = services.BuildServiceProvider();
        try { _ = provider.GetRequiredService<IOptions<JwtOptions>>().Value; }
        catch (OptionsValidationException) { return Task.CompletedTask; }
        throw new InvalidOperationException("Invalid JWT configuration was accepted.");
    }

    private static async Task WithApp(Func<WebApplication, HttpClient, string, string, Task> run)
    {
        var omarPassword = Guid.NewGuid().ToString("N");
        var alicePassword = Guid.NewGuid().ToString("N");
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.Configuration.AddInMemoryCollection(PayrollTestConfiguration.Values);
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:SecretKey"] = "a-test-signing-key-with-at-least-32-characters",
            ["Jwt:Issuer"] = "AuthTests", ["Jwt:Audience"] = "AuthTests"
        });
        builder.Logging.ClearProviders();
        builder.Services.AddPresentation(builder.Configuration);
        builder.Services.AddApplication(builder.Configuration);
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddControllers().AddApplicationPart(typeof(AuthController).Assembly);
        builder.Services.AddScoped(_ => new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options);
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var app = builder.Build();
        app.UseExceptionHandler(); app.UseAuthentication(); app.UseAuthorization(); app.MapControllers();
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await context.Database.EnsureCreatedAsync();
            await EmployeeSeed.SeedAsync(context);
            var departmentId = await context.Departments.Select(department => department.Id).FirstAsync();
            context.Employees.Add(Employee.Create(new EmployeeInput("Uncredentialed sample", "uncredentialed@example.test",
                "Engineer", departmentId, new DateOnly(2024, 1, 1), 10000m, EmployeeStatus.Active, []),
                DateOnly.FromDateTime(DateTime.UtcNow)).Value);
            await context.SaveChangesAsync();
            await AuthSeed.SeedAsync(context, scope.ServiceProvider.GetRequiredService<IPasswordHasher>(),
                omarPassword, alicePassword);
        }
        await app.StartAsync();
        try
        {
            using var client = new HttpClient
            {
                BaseAddress = new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single())
            };
            await run(app, client, omarPassword, alicePassword);
        }
        finally { await app.StopAsync(); }
    }

    private static async Task<string> DeniedLogin(HttpClient client, string email, string password)
    {
        using var response = await client.PostAsJsonAsync("/auth/login", new { email, password });
        Check(response.StatusCode == HttpStatusCode.Unauthorized);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("code").GetString() ?? string.Empty;
    }

    private static async Task<string> Token(HttpClient client, string email, string password)
    {
        using var response = await client.PostAsJsonAsync("/auth/login", new { email, password });
        Check(response.StatusCode == HttpStatusCode.OK);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("accessToken").GetString()!;
    }

    private static async Task SetStatus(WebApplication app, EmployeeStatus status)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var alice = await context.Employees.SingleAsync(employee => employee.Email == "alice.morgan@example.test");
        context.Entry(alice).Property(employee => employee.Status).CurrentValue = status;
        await context.SaveChangesAsync();
    }

    private static async Task SetRole(WebApplication app, EmployeeRole role)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var alice = await context.Employees.SingleAsync(employee => employee.Email == "alice.morgan@example.test");
        context.Entry(alice).Property(employee => employee.Role).CurrentValue = role;
        await context.SaveChangesAsync();
    }

    private static async Task DeleteAlice(WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var alice = await context.Employees.SingleAsync(employee => employee.Email == "alice.morgan@example.test");
        context.Employees.Remove(alice);
        await context.SaveChangesAsync();
    }

    private static void Check(bool condition, string message = "Authentication assertion failed")
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
