using System.Globalization;
using System.Text.Json;
using Application.Abstractions.Pageination;
using Application.UseCases.Employees.Queries.GetEmployees;
using Web.Api.Contracts.Employees;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Application;
using Application.Abstractions.Persistence;
using Domain.Abstractions.Contracts;
using Domain.Common;
using Domain.Entities.Employees;
using Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Logging;
using Web.Api;
using Web.Api.Controllers;

internal static class EmployeeBrowseTests
{
    public static readonly (string Name, Func<Task> Run)[] Cases =
    [
        ("Employee list monetary JSON preserves SQL limit and two decimal places", Money),
        ("Employee sample seed is repeatable and preserves existing rows", Seed),
        ("Department and employee seed retains changed and deleted values and audits", SeedRetention),
        ("Department FK rejects missing membership without cascade deletion", DepartmentForeignKey),
        ("Employee list uses relational filtering, stable paging and read-only pipeline", RelationalList),
        ("HTTP employee list returns typed summaries and consistent pagination problems", HttpList)
    ];

    private static async Task HttpList()
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.Configuration.AddInMemoryCollection(PayrollTestConfiguration.Values);
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:SecretKey"] = "a-test-signing-key-with-at-least-32-characters", ["Jwt:Issuer"] = "AuthTests", ["Jwt:Audience"] = "AuthTests"
        });
        builder.Logging.ClearProviders();
        builder.Services.AddPresentation(builder.Configuration);
        builder.Services.AddApplication(builder.Configuration);
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddControllers().AddApplicationPart(typeof(EmployeesController).Assembly);
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();
        builder.Services.AddScoped(_ => new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options);
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var app = builder.Build();
        app.UseExceptionHandler();
        app.UseSwagger();
        app.UseAuthentication(); app.UseAuthorization(); app.MapControllers();
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await context.Database.EnsureCreatedAsync();
            await EmployeeSeed.SeedAsync(context);
        }
        await app.StartAsync();
        try
        {
            using var client = new HttpClient { BaseAddress = new Uri(app.Services.GetRequiredService<IServer>()
                .Features.Get<IServerAddressesFeature>()!.Addresses.Single()) };
            await AuthTestClient.AsHr(app, client);
            using var response = await client.GetAsync("/employees?pageSize=1&search=%20aLiCe%20");
            if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"Employee HTTP failed: {(int)response.StatusCode}");
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var employee = json.RootElement.GetProperty("items")[0];
            if ((int)response.StatusCode != 200 || employee.GetProperty("fullName").GetString() != "Alice Morgan"
                || employee.GetProperty("baseMonthlySalary").GetString() != "10000.00"
                || !employee.TryGetProperty("departmentId", out var departmentId)
                || departmentId.GetGuid() != Guid.Parse("20000000-0000-0000-0000-000000000001")
                || employee.GetProperty("departmentName").GetString() != "Engineering"
                || employee.TryGetProperty("department", out _))
                throw new InvalidOperationException("Employee list HTTP response was incorrect");
            foreach (var query in new[] { "pageNumber=0", "pageSize=101", "pageNumber=2147483647&pageSize=100", "pageSize=oops" })
            {
                using var invalid = await client.GetAsync("/employees?" + query);
                using var problem = JsonDocument.Parse(await invalid.Content.ReadAsStringAsync());
                if ((int)invalid.StatusCode != 400 || invalid.Content.Headers.ContentType?.MediaType != "application/problem+json"
                    || !problem.RootElement.TryGetProperty("errors", out var errors) || !errors.EnumerateObject().Any())
                    throw new InvalidOperationException("Invalid pagination did not return field-level Problem Details");
            }
            using var schema = JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json"));
            var salarySchema = schema.RootElement.GetProperty("components").GetProperty("schemas")
                .GetProperty("EmployeeSummaryResponse").GetProperty("properties").GetProperty("baseMonthlySalary");
            if (salarySchema.GetProperty("type").GetString() != "string"
                || !salarySchema.GetProperty("description").GetString()!.Contains("decimal string"))
                throw new InvalidOperationException("OpenAPI did not describe salary as a decimal string");
        }
        finally { await app.StopAsync(); }
    }

    private static async Task RelationalList()
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var services = new ServiceCollection();
        services.AddLogging();
        var configuration = new ConfigurationBuilder().Build();
        services.AddApplication(configuration);
        services.AddInfrastructure(configuration);
        var probe = new ReadProbe();
        services.AddScoped(_ => new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection).AddInterceptors(probe).Options);
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.EnsureCreatedAsync();
        await EmployeeSeed.SeedAsync(context);
        var repository = scope.ServiceProvider.GetRequiredService<IGenericRepository<Employee>>();
        var removed = await repository.GetByIdForUpdateAsync(Guid.Parse("10000000-0000-0000-0000-000000000002"));
        repository.Delete(removed!);
        await scope.ServiceProvider.GetRequiredService<ITransactionManager>().SaveChangesAsync();
        context.ChangeTracker.Clear();
        var saves = probe.Saves;
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var page = await sender.Send(new GetEmployeesQuery(2, 1));
        if (page.Value.PageCount != 2 || page.Value.Items.Single().FullName != "Maya Patel"
            || !page.Value.HasPreviousPage || page.Value.HasNextPage)
            throw new InvalidOperationException("Relational paging included deleted rows or had unstable ordering");
        var search = await sender.Send(new GetEmployeesQuery(1, 20, "  aLiCe  "));
        if (search.Value.Items.Single().FullName != "Alice Morgan"
            || search.Value.Items.Single().DepartmentId != Guid.Parse("20000000-0000-0000-0000-000000000001")
            || search.Value.Items.Single().DepartmentName != "Engineering")
            throw new InvalidOperationException("Relational name search failed");
        var empty = await sender.Send(new GetEmployeesQuery(1, 20, "unmatched"));
        if (empty.Value.Items.Count != 0 || empty.Value.PageCount != 0)
            throw new InvalidOperationException("Unmatched relational search was not empty");
        var invalid = await sender.Send(new GetEmployeesQuery(0, 101));
        if (invalid.IsSuccess || invalid.Error is not ValidationError errors
            || !errors.Errors.Any(error => error.PropertyName == "pageNumber")
            || !errors.Errors.Any(error => error.PropertyName == "pageSize"))
            throw new InvalidOperationException("List pagination bypassed validation pipeline");
        if (context.ChangeTracker.Entries().Any() || probe.Saves != saves || context.Database.CurrentTransaction is not null)
            throw new InvalidOperationException("Employee query tracked or saved changes or opened a transaction");
    }

    private sealed class ReadProbe : SaveChangesInterceptor
    {
        public int Saves;
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Saves++;
            return ValueTask.FromResult(result);
        }
    }

    private static async Task Seed()
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var context = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options, new HttpContextAccessor());
        await context.Database.EnsureCreatedAsync();
        await EmployeeSeed.SeedAsync(context);
        var first = await context.Employees.OrderBy(employee => employee.Id).FirstAsync();
        UpdateRetainedEmployee(first, "Changed locally", first.Status);
        await context.SaveChangesAsync();
        await EmployeeSeed.SeedAsync(context);
        if (await context.Employees.CountAsync() != 3 || first.JobTitle != "Changed locally")
            throw new InvalidOperationException("Seed duplicated or overwrote employee data");
        context.Employees.Remove(first);
        await context.SaveChangesAsync();
        await EmployeeSeed.SeedAsync(context);
        if (await context.Employees.CountAsync() != 2)
            throw new InvalidOperationException("Seed restored a removed sample");
    }

    public static async Task<int> SqlAcceptance()
    {
        const string database = "EmployeePayroll_Acceptance_20261210_1a2604f";
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? throw new InvalidOperationException("Explicit acceptance connection required");
        var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString);
        if (connection.InitialCatalog != database || connection.DataSource != "localhost")
            throw new InvalidOperationException("Only the assigned acceptance database is authorized");
        await using var context = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connectionString).Options, new HttpContextAccessor());
        if ((await context.Database.GetPendingMigrationsAsync()).Any())
            throw new InvalidOperationException("Acceptance migrations are pending");
        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            async Task<string> Snapshot() => JsonSerializer.Serialize(new {
                Employees = await context.Employees.IgnoreQueryFilters().AsNoTracking().OrderBy(employee => employee.Id).ToArrayAsync(),
                Departments = await context.Departments.IgnoreQueryFilters().AsNoTracking().OrderBy(department => department.Id).ToArrayAsync()
            });
            var before = await Snapshot();
            var beforeAllCount = await context.Employees.IgnoreQueryFilters().CountAsync();
            var beforeActiveCount = await context.Employees.CountAsync();
            await EmployeeSeed.SeedAsync(context);
            context.ChangeTracker.Clear();
            await EmployeeSeed.SeedAsync(context);
            context.ChangeTracker.Clear();
            if (before != await Snapshot() || await context.Employees.IgnoreQueryFilters().CountAsync() != beforeAllCount)
                throw new InvalidOperationException("SQL seed changed retained employees/departments or audits");
            var alice = await context.Employees.SingleAsync(employee => employee.FullName == "Alice Morgan");
            UpdateRetainedEmployee(alice, "Transactional retention fixture", alice.Status, 9999999999999999.99m);
            await context.SaveChangesAsync();
            context.Employees.Remove(alice);
            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();
            var deleted = await Snapshot();
            await EmployeeSeed.SeedAsync(context);
            context.ChangeTracker.Clear();
            await EmployeeSeed.SeedAsync(context);
            context.ChangeTracker.Clear();
            if (deleted != await Snapshot() || await context.Employees.CountAsync() != beforeActiveCount - 1)
                throw new InvalidOperationException("SQL seed changed/restored deleted values or audits");
            Console.WriteLine($"PASS SQL Server: {beforeAllCount} retained employees; repeated seed preserves all values/audits, including modified soft-deleted employee (rolled back)");
        }
        finally { await transaction.RollbackAsync(); }
        return 0;
    }

    private static async Task SeedRetention()
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var context = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options, new HttpContextAccessor());
        await context.Database.EnsureCreatedAsync();
        // A retained catalog name with a non-sample ID must be reused, not overwritten.
        var engineering = new Domain.Entities.Departments.Department
            { Id = Guid.Parse("30000000-0000-0000-0000-000000000001"), Name = "Engineering" };
        context.Departments.Add(engineering);
        await context.SaveChangesAsync();
        await EmployeeSeed.SeedAsync(context);
        var alice = await context.Employees.SingleAsync(employee => employee.FullName == "Alice Morgan");
        if (alice.DepartmentId != engineering.Id)
            throw new InvalidOperationException("Seed did not reuse the retained department ID");
        UpdateRetainedEmployee(alice, "Retained title", EmployeeStatus.Inactive, 9999999999999999.99m);
        var finance = await context.Departments.SingleAsync(department => department.Name == "Finance");
        finance.Name = "Retained department";
        await context.SaveChangesAsync();
        context.Employees.Remove(alice);
        var people = await context.Departments.SingleAsync(department => department.Name == "People");
        people.IsDeleted = true;
        people.DeletedAt = new DateTime(2022, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        async Task<string> Snapshot() => JsonSerializer.Serialize(new {
            Employees = await context.Employees.IgnoreQueryFilters().AsNoTracking().OrderBy(employee => employee.Id).ToArrayAsync(),
            Departments = await context.Departments.IgnoreQueryFilters().AsNoTracking().OrderBy(department => department.Id).ToArrayAsync()
        });
        var before = await Snapshot();
        await EmployeeSeed.SeedAsync(context);
        context.ChangeTracker.Clear();
        await EmployeeSeed.SeedAsync(context);
        context.ChangeTracker.Clear();
        if (before != await Snapshot())
            throw new InvalidOperationException("Repeated seed changed retained values, deletion state, IDs or audit fields");
    }

    private static async Task DepartmentForeignKey()
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var context = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options, new HttpContextAccessor());
        await context.Database.EnsureCreatedAsync();
        await EmployeeSeed.SeedAsync(context);
        try
        {
            await context.Database.ExecuteSqlRawAsync("UPDATE Employees SET DepartmentId = '90000000-0000-0000-0000-000000000009'");
            throw new InvalidOperationException("Missing department FK was accepted");
        }
        catch (Microsoft.Data.Sqlite.SqliteException error) when (error.SqliteErrorCode == 19) { }
        try
        {
            await context.Database.ExecuteSqlRawAsync("DELETE FROM Departments");
            throw new InvalidOperationException("Department deletion cascaded through employees");
        }
        catch (Microsoft.Data.Sqlite.SqliteException error) when (error.SqliteErrorCode == 19) { }
        if (await context.Employees.CountAsync() != 3)
            throw new InvalidOperationException("FK checks changed employees");
    }

    private static void UpdateRetainedEmployee(Employee employee, string title, EmployeeStatus status, decimal? salary = null)
    {
        var input = new EmployeeInput(employee.FullName, employee.Email, title, employee.DepartmentId,
            employee.HireDate, salary ?? employee.BaseMonthlySalary, status,
            employee.PayComponents.Select(item => new EmployeePayComponentInput(item.PayComponentTypeId, item.Amount)).ToArray());
        if (employee.Update(input, DateOnly.FromDateTime(DateTime.UtcNow)).IsFailure)
            throw new InvalidOperationException("Retention fixture update failed validation");
    }

    private static Task Money()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var page = new PageinatedList<EmployeeSummary>([
                new(Guid.NewGuid(), "Example", "example@example.test", "Engineer", Guid.Parse("20000000-0000-0000-0000-000000000001"), "Engineering",
                    new(2020, 1, 1), 9999999999999999.99m, "Active"),
                new(Guid.NewGuid(), "Second", "second@example.test", "Engineer", Guid.Parse("20000000-0000-0000-0000-000000000001"), "Engineering",
                    new(2020, 1, 1), 10000m, "Inactive")], 1, 20, 2);
            var json = JsonSerializer.Serialize(EmployeePageResponse.From(page), new JsonSerializerOptions(JsonSerializerDefaults.Web));
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.GetProperty("items")[0].GetProperty("baseMonthlySalary").GetString() != "9999999999999999.99"
                || root.GetProperty("items")[1].GetProperty("baseMonthlySalary").GetString() != "10000.00"
                || root.GetProperty("items")[0].GetProperty("hireDate").GetString() != "2020-01-01"
                || root.GetProperty("pageCount").GetInt32() != 1
                || root.TryGetProperty("totalCount", out _))
                throw new InvalidOperationException("Employee list contract changed");
        }
        finally { CultureInfo.CurrentCulture = originalCulture; }
        return Task.CompletedTask;
    }
}
