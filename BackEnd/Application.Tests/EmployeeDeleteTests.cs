using System.Net;
using System.Text.Json;
using Application;
using Domain.Entities;
using Domain.Entities.Employees;
using Infrastructure;
using Infrastructure.Database;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Web.Api;
using Web.Api.Controllers;

internal static class EmployeeDeleteTests
{
    public static readonly (string Name, Func<Task> Run)[] Cases =
    [ ("HTTP deletion soft-deletes current items, reserves email, preserves catalogs and rolls back failures", Delete) ];

    private static void Check(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }

    private static async Task Delete()
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var failure = new FailAfterWrite();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.Configuration.AddInMemoryCollection(PayrollTestConfiguration.Values);
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        { ["Jwt:SecretKey"] = "a-test-signing-key-with-at-least-32-characters", ["Jwt:Issuer"] = "AuthTests", ["Jwt:Audience"] = "AuthTests" });
        builder.Logging.ClearProviders();
        builder.Services.AddPresentation(builder.Configuration);
        builder.Services.AddApplication(builder.Configuration);
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddControllers().AddApplicationPart(typeof(EmployeesController).Assembly);
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();
        builder.Services.AddScoped(_ => new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection).AddInterceptors(failure).Options);
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var app = builder.Build();
        app.UseExceptionHandler();
        app.UseSwagger();
        app.UseAuthentication(); app.UseAuthorization(); app.MapControllers();
        Guid id, otherId;
        string departmentBefore, typesBefore, otherBefore;
        (Guid Id, Guid EmployeeId, Guid PayComponentTypeId, decimal Amount)[] itemsBefore;
        static string Snapshot(IEnumerable<BaseEntity> rows) => JsonSerializer.Serialize(rows.OrderBy(row => row.Id).Select(row =>
            new { row.Id, row.IsDeleted, CreatedOn = row.CreatedOn.Ticks, row.CreatedById, UpdatedOn = row.UpdatedOn?.Ticks, row.UpdatedById, DeletedAt = row.DeletedAt?.Ticks, row.DeletedBy }));
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await context.Database.EnsureCreatedAsync();
            await EmployeeSeed.SeedAsync(context);
            var departmentId = await context.Departments.Select(row => row.Id).FirstAsync();
            var typeIds = await context.PayComponentTypes.Select(row => row.Id).Take(2).ToArrayAsync();
            var employee = Employee.Create(new("Delete fixture", "delete@example.test", "Engineer", departmentId,
                new(2020, 1, 1), 10000m, EmployeeStatus.Active, [new(typeIds[0], 0m), new(typeIds[1], 50m)]), new(2026, 12, 11)).Value;
            var other = Employee.Create(new("Other fixture", "other-delete@example.test", "Engineer", departmentId,
                new(2020, 1, 1), 100m, EmployeeStatus.Active, [new(typeIds[0], 10m)]), new(2026, 12, 11)).Value;
            context.Employees.AddRange(employee, other);
            await context.SaveChangesAsync();
            id = employee.Id; otherId = other.Id;
            departmentBefore = Snapshot(await context.Departments.ToListAsync());
            typesBefore = Snapshot(await context.PayComponentTypes.ToListAsync());
            otherBefore = Snapshot([other, .. other.PayComponents]);
            itemsBefore = employee.PayComponents.OrderBy(row => row.Id).Select(row => (row.Id, row.EmployeeId, row.PayComponentTypeId, row.Amount)).ToArray();
        }
        await app.StartAsync();
        try
        {
            using var client = new HttpClient { BaseAddress = new(app.Services.GetRequiredService<IServer>()
                .Features.Get<IServerAddressesFeature>()!.Addresses.Single()) };
            await AuthTestClient.AsHr(app, client);
            var departmentContract = await client.GetStringAsync("/departments");
            var typeContract = await client.GetStringAsync("/pay-component-types");
            var otherContract = await client.GetStringAsync($"/employees/{otherId}");
            using var deleted = await client.DeleteAsync($"/employees/{id}");
            Check(deleted.StatusCode == HttpStatusCode.NoContent, $"Delete returned {deleted.StatusCode}, expected 204");
            Check((await deleted.Content.ReadAsByteArrayAsync()).Length == 0, "204 has a response body");
            foreach (var response in new[] { await client.GetAsync($"/employees/{id}"),
                await client.DeleteAsync($"/employees/{id}"), await client.DeleteAsync($"/employees/{Guid.NewGuid()}") })
            {
                using (response)
                {
                    Check(response.StatusCode == HttpStatusCode.NotFound, "Unavailable employee must return 404");
                    using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                    Check(problem.RootElement.GetProperty("code").GetString() == "Employee.NotFound", "NotFound code lost");
                }
            }
            using var malformed = await client.DeleteAsync("/employees/not-a-guid");
            Check(malformed.StatusCode == HttpStatusCode.BadRequest, "Malformed id must return 400");
            using var list = JsonDocument.Parse(await client.GetStringAsync("/employees?search=Delete%20fixture"));
            Check(list.RootElement.GetProperty("items").GetArrayLength() == 0, "Deleted employee appears in list");
            Check(await client.GetStringAsync("/departments") == departmentContract, "Department contract changed");
            Check(await client.GetStringAsync("/pay-component-types") == typeContract, "Type contract changed");
            Check(await client.GetStringAsync($"/employees/{otherId}") == otherContract, "Other employee changed");
            await using (var scope = app.Services.CreateAsyncScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var stored = await context.Employees.IgnoreQueryFilters().SingleAsync(row => row.Id == id);
                var components = await context.EmployeePayComponents.IgnoreQueryFilters().Where(row => row.EmployeeId == id).ToListAsync();
                Check(components.Count == 2 && new BaseEntity[] { stored }.Concat(components).All(row => row.IsDeleted && row.DeletedAt is not null && row.DeletedBy == Guid.Parse("10000000-0000-0000-0000-000000000002")), "Physical deletion or authenticated deletion audit missing");
                Check(components.All(row => row.DeletedAt == stored.DeletedAt), "Graph did not share the save boundary");
                Check(stored.FullName == "Delete fixture" && stored.Email == "delete@example.test" && stored.BaseMonthlySalary == 10000m && stored.UpdatedOn is null, "Deletion changed employee data");
                Check(components.OrderBy(row => row.Id).Select(row => (row.Id, row.EmployeeId, row.PayComponentTypeId, row.Amount)).SequenceEqual(itemsBefore), "Deletion changed component data");
                Check(!await context.EmployeePayComponents.AnyAsync(row => row.EmployeeId == id), "Components bypassed soft-delete filter");
                Check(Snapshot(await context.Departments.ToListAsync()) == departmentBefore && Snapshot(await context.PayComponentTypes.ToListAsync()) == typesBefore, "Catalog audit fields changed");
                var other = await context.Employees.Include(row => row.PayComponents).SingleAsync(row => row.Id == otherId);
                Check(Snapshot([other, .. other.PayComponents]) == otherBefore, "Other employee audit fields changed");
                var reuse = Employee.Create(new("Reuse", " DELETE@example.test ", "Engineer", stored.DepartmentId,
                    new(2020, 1, 1), 100m, EmployeeStatus.Active, []), new(2026, 12, 11)).Value;
                context.Employees.Add(reuse);
                try { await context.SaveChangesAsync(); throw new InvalidOperationException("Deleted email was reused"); }
                catch (DbUpdateException error) when (error.InnerException is Microsoft.Data.Sqlite.SqliteException { SqliteExtendedErrorCode: 2067 }) { }
            }
            failure.FailNext = true;
            using var failed = await client.DeleteAsync($"/employees/{otherId}");
            Check(failed.StatusCode == HttpStatusCode.InternalServerError, "Injected save failure was not surfaced");
            Check(!(await failed.Content.ReadAsStringAsync()).Contains("sensitive-delete-failure"), "Exception details leaked");
            Check(await client.GetStringAsync($"/employees/{otherId}") == otherContract, "Failed delete was not rolled back");
            await using (var scope = app.Services.CreateAsyncScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var other = await context.Employees.IgnoreQueryFilters().Include(row => row.PayComponents).SingleAsync(row => row.Id == otherId);
                Check(Snapshot([other, .. other.PayComponents]) == otherBefore, "Rollback retained deletion audits");
            }
            using var retry = await client.DeleteAsync($"/employees/{otherId}");
            Check(retry.StatusCode == HttpStatusCode.NoContent, "Delete could not recover after rollback");
            using var schema = JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json"));
            var responses = schema.RootElement.GetProperty("paths").GetProperty("/employees/{id}").GetProperty("delete").GetProperty("responses");
            Check(responses.TryGetProperty("204", out _) && responses.TryGetProperty("404", out _), "Delete missing from OpenAPI");
        }
        finally { await app.StopAsync(); }
    }

    private sealed class FailAfterWrite : SaveChangesInterceptor
    {
        public bool FailNext;
        public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
        {
            if (FailNext) { FailNext = false; throw new InvalidOperationException("sensitive-delete-failure"); }
            return ValueTask.FromResult(result);
        }
    }
}
