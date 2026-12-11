using System.Net.Http.Json;
using System.Text.Json;
using Application;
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
using Web.Api.Contracts.Employees;
using Web.Api.Controllers;

internal static class EmployeeUpdateTests
{
    public static readonly (string Name, Func<Task> Run)[] Cases =
    [
        ("PUT changes department immediately and GET reload agrees", DepartmentChange),
        ("PUT synchronizes mixed-kind tracked items and soft-deletes omissions", MixedComponents),
        ("PUT validation and email conflicts preserve the complete saved employee", AtomicFailures),
        ("PUT persistence failures roll back and missing or deleted employees return 404", PersistenceFailures)
    ];

    private static async Task DepartmentChange()
    {
        await using var fixture = await Fixture.Start();
        var request = fixture.Input;
        using var created = await fixture.Client.PostAsJsonAsync("/employees", request);
        Check((int)created.StatusCode == 201, "Create fixture failed");
        var location = created.Headers.Location!;
        var updated = request with { DepartmentId = fixture.OtherDepartment, Status = "Inactive", FullName = " Updated employee " };
        using var response = await fixture.Client.PutAsJsonAsync(location, updated);
        Check((int)response.StatusCode == 200, $"Expected PUT 200, got {(int)response.StatusCode}");
        using var detail = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Check(detail.RootElement.GetProperty("departmentId").GetGuid() == fixture.OtherDepartment);
        Check(detail.RootElement.GetProperty("departmentName").GetString() == fixture.OtherDepartmentName,
            "PUT returned the old department name");
        Check(detail.RootElement.GetProperty("status").GetString() == "Inactive");
        Check(detail.RootElement.GetProperty("fullName").GetString() == "Updated employee");
        Check(await fixture.Client.GetStringAsync(location) == detail.RootElement.GetRawText(), "GET disagrees with PUT");
        using var active = await fixture.Client.PutAsJsonAsync(location, updated with { Status = "Active" });
        Check((int)active.StatusCode == 200);
        using var activeDetail = JsonDocument.Parse(await fixture.Client.GetStringAsync(location));
        Check(activeDetail.RootElement.GetProperty("status").GetString() == "Active");
    }

    private static void Check(bool condition, string message = "Employee update contract failed")
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static async Task MixedComponents()
    {
        await using var fixture = await Fixture.Start();
        using var catalog = JsonDocument.Parse(await fixture.Client.GetStringAsync("/pay-component-types"));
        var types = catalog.RootElement.EnumerateArray().ToArray();
        var housing = types[0].GetProperty("id").GetGuid();
        var transport = types[1].GetProperty("id").GetGuid();
        var loan = types[2].GetProperty("id").GetGuid();
        var other = types[3].GetProperty("id").GetGuid();
        var input = fixture.Input with { PayComponents = [new(housing, "100.00"), new(transport, "200.00"), new(loan, "12.34")] };
        using var created = await fixture.Client.PostAsJsonAsync("/employees", input);
        Check((int)created.StatusCode == 201);
        var location = created.Headers.Location!;
        using var initial = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        var employeeId = initial.RootElement.GetProperty("id").GetGuid();
        var before = await fixture.Items(employeeId);
        var update = input with { PayComponents = [new(other, "0.00"), new(loan, "12.34"), new(housing, "150.50")] };
        using var response = await fixture.Client.PutAsJsonAsync(location, update);
        Check((int)response.StatusCode == 200, $"Mixed-kind PUT expected 200, got {(int)response.StatusCode}");
        using var detail = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var components = detail.RootElement.GetProperty("payComponents").EnumerateArray().ToArray();
        Check(components.Select(item => item.GetProperty("payComponentTypeId").GetGuid()).SequenceEqual(new[] { housing, loan, other }));
        Check(components.Select(item => item.GetProperty("amount").GetString()).SequenceEqual(new[] { "150.50", "12.34", "0.00" }));
        Check(components.Select(item => item.GetProperty("kind").GetString()).SequenceEqual(new[] { "Allowance", "Deduction", "Deduction" }));
        Check(await fixture.Client.GetStringAsync(location) == detail.RootElement.GetRawText());
        var after = await fixture.Items(employeeId);
        Check(after.Length == 4, "Omitted item was physically removed or retained items were replaced");
        foreach (var type in new[] { housing, loan })
            Check(after.Single(item => item.PayComponentTypeId == type).Id == before.Single(item => item.PayComponentTypeId == type).Id,
                "Retained row identity changed");
        var omitted = after.Single(item => item.PayComponentTypeId == transport);
        Check(omitted.IsDeleted && omitted.DeletedAt is not null && omitted.Amount == 200m, "Omission did not use centralized soft deletion");
        using var restored = await fixture.Client.PutAsJsonAsync(location, input);
        Check((int)restored.StatusCode == 200, "Readding a previously omitted type failed");
        using var empty = await fixture.Client.PutAsJsonAsync(location, input with { PayComponents = [] });
        Check((int)empty.StatusCode == 200);
        using var emptyDetail = JsonDocument.Parse(await fixture.Client.GetStringAsync(location));
        Check(emptyDetail.RootElement.GetProperty("payComponents").GetArrayLength() == 0);
        using var unchangedCatalog = JsonDocument.Parse(await fixture.Client.GetStringAsync("/pay-component-types"));
        Check(unchangedCatalog.RootElement.GetRawText() == catalog.RootElement.GetRawText(), "Edit modified catalog rows");
    }

    private static async Task AtomicFailures()
    {
        await using var fixture = await Fixture.Start();
        using var catalog = JsonDocument.Parse(await fixture.Client.GetStringAsync("/pay-component-types"));
        var type = catalog.RootElement[0].GetProperty("id").GetGuid();
        var input = fixture.Input with { PayComponents = [new(type, "123.45")] };
        using var created = await fixture.Client.PostAsJsonAsync("/employees", input);
        Check((int)created.StatusCode == 201);
        var location = created.Headers.Location!;
        using var other = await fixture.Client.PostAsJsonAsync("/employees", input with { Email = "other@example.test" });
        Check((int)other.StatusCode == 201);
        var before = await fixture.Client.GetStringAsync(location);
        var change = input with { FullName = "Should not persist", DepartmentId = fixture.OtherDepartment, Status = "Inactive", BaseMonthlySalary = "0.01", PayComponents = [] };
        async Task Invalid(object body, string field, int status = 400)
        {
            using var response = await fixture.Client.PutAsJsonAsync(location, body);
            Check((int)response.StatusCode == status, $"Expected {status} for {field}, got {(int)response.StatusCode}");
            using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Check(problem.RootElement.GetProperty("errors").TryGetProperty(field, out _), "Missing exact error path: " + field);
            if (status == 409) Check(problem.RootElement.GetProperty("code").GetString() == "Employee.EmailNotUnique");
            Check(await fixture.Client.GetStringAsync(location) == before, "Failed PUT partially changed saved data");
        }
        await Invalid(change with { Email = " OTHER@example.test " }, "email", 409);
        await Invalid(change with { DepartmentId = null }, "departmentId");
        await Invalid(change with { DepartmentId = Guid.NewGuid() }, "departmentId");
        await Invalid(change with { PayComponents = null }, "payComponents");
        await Invalid(change with { PayComponents = [new(type, "0"), new(type, "1")] }, "payComponents[1].payComponentTypeId");
        await Invalid(change with { PayComponents = [new(Guid.NewGuid(), "1")] }, "payComponents[0].payComponentTypeId");
        await Invalid(change with { PayComponents = [null] }, "payComponents[0].payComponentTypeId");
        foreach (var amount in new[] { "-0.01", "0.001", "10000000000000000", "1e3", "" })
            await Invalid(change with { PayComponents = [new(type, amount)] }, "payComponents[0].amount");
        await Invalid(change with { Status = null }, "status");
        await Invalid(change with { Status = "0" }, "status");
        await Invalid(change with { HireDate = "2999-01-01" }, "hireDate");
        await Invalid(change with { Email = "invalid" }, "email");
        await Invalid(change with { BaseMonthlySalary = "1.001" }, "baseMonthlySalary");
        using var self = await fixture.Client.PutAsJsonAsync(location, input with { Email = " EDIT@example.test " });
        Check((int)self.StatusCode == 200, "Own case-insensitive email was rejected");
    }

    private static async Task PersistenceFailures()
    {
        await using var fixture = await Fixture.Start();
        using var catalog = JsonDocument.Parse(await fixture.Client.GetStringAsync("/pay-component-types"));
        var type = catalog.RootElement[0].GetProperty("id").GetGuid();
        var newType = catalog.RootElement[2].GetProperty("id").GetGuid();
        var input = fixture.Input with { PayComponents = [new(type, "123.45")] };
        using var created = await fixture.Client.PostAsJsonAsync("/employees", input);
        Check((int)created.StatusCode == 201);
        var location = created.Headers.Location!;
        var before = await fixture.Client.GetStringAsync(location);
        using var beforeDetail = JsonDocument.Parse(before);
        var employeeId = beforeDetail.RootElement.GetProperty("id").GetGuid();
        var originalItem = (await fixture.Items(employeeId)).Single();
        var change = input with { FullName = "Should roll back", DepartmentId = fixture.OtherDepartment, Status = "Inactive", PayComponents = [new(newType, "20.00")] };
        fixture.LateFailure.FailNext = true;
        using var failed = await fixture.Client.PutAsJsonAsync(location, change);
        Check((int)failed.StatusCode == 500);
        Check(!(await failed.Content.ReadAsStringAsync()).Contains("test-only-sensitive"));
        Check(await fixture.Client.GetStringAsync(location) == before, "Exception after executed writes did not roll back entire graph");
        var rolledBackItems = await fixture.Items(employeeId);
        Check(rolledBackItems.Length == 1 && rolledBackItems[0].Id == originalItem.Id && !rolledBackItems[0].IsDeleted
            && rolledBackItems[0].Amount == 123.45m, "Failed graph write left hidden component changes");
        using var retry = await fixture.Client.PutAsJsonAsync(location, change);
        Check((int)retry.StatusCode == 200, "Failure leaked pending state into retry");
        using var reserved = await fixture.Client.PostAsJsonAsync("/employees", input with { Email = "deleted@example.test" });
        Check((int)reserved.StatusCode == 201);
        using var reservedDetail = JsonDocument.Parse(await reserved.Content.ReadAsStringAsync());
        await fixture.DeleteFixture(reservedDetail.RootElement.GetProperty("id").GetGuid());
        var saved = await fixture.Client.GetStringAsync(location);
        using var reservedConflict = await fixture.Client.PutAsJsonAsync(location, input with { Email = "DELETED@example.test" });
        // SQLite proves reserved-email integrity/rollback. The existing named SQL Server constraint mapper owns production 409.
        Check((int)reservedConflict.StatusCode == 500);
        Check(await fixture.Client.GetStringAsync(location) == saved, "Reserved email failure partially persisted");
        using var missing = await fixture.Client.PutAsJsonAsync("/employees/" + Guid.NewGuid(), input);
        Check((int)missing.StatusCode == 404);
        using var missingProblem = JsonDocument.Parse(await missing.Content.ReadAsStringAsync());
        Check(missingProblem.RootElement.GetProperty("code").GetString() == "Employee.NotFound");
        using var missingWithUnavailableCatalog = await fixture.Client.PutAsJsonAsync("/employees/" + Guid.Empty,
            input with { DepartmentId = Guid.NewGuid(), PayComponents = [new(Guid.NewGuid(), "1.00")] });
        Check((int)missingWithUnavailableCatalog.StatusCode == 404, "Catalog validation replaced missing-target404");
        using var invalidBeforeLookup = await fixture.Client.PutAsJsonAsync("/employees/" + Guid.Empty,
            input with { BaseMonthlySalary = "0.00" });
        Check((int)invalidBeforeLookup.StatusCode == 400, "Missing-target lookup replaced basic input400");
        using var invalidProblem = JsonDocument.Parse(await invalidBeforeLookup.Content.ReadAsStringAsync());
        Check(invalidProblem.RootElement.GetProperty("errors").GetProperty("baseMonthlySalary")[0].GetProperty("code").GetString() == "Employee.SalaryInvalid");
        using var detail = JsonDocument.Parse(saved);
        await fixture.DeleteFixture(detail.RootElement.GetProperty("id").GetGuid());
        using var deleted = await fixture.Client.PutAsJsonAsync(location, input);
        Check((int)deleted.StatusCode == 404);
        using var deletedProblem = JsonDocument.Parse(await deleted.Content.ReadAsStringAsync());
        Check(deletedProblem.RootElement.GetProperty("code").GetString() == "Employee.NotFound");
    }

    private sealed class FailAfterWrite : SaveChangesInterceptor
    {
        public bool FailNext;
        public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
        {
            if (FailNext) { FailNext = false; throw new InvalidOperationException("test-only-sensitive-write-failure"); }
            return ValueTask.FromResult(result);
        }
    }

    private sealed class Fixture(WebApplication app, Microsoft.Data.Sqlite.SqliteConnection connection, HttpClient client,
        EmployeeWriteRequest input, Guid otherDepartment, string otherDepartmentName, FailAfterWrite lateFailure) : IAsyncDisposable
    {
        public HttpClient Client { get; } = client;
        public EmployeeWriteRequest Input { get; } = input;
        public Guid OtherDepartment { get; } = otherDepartment;
        public string OtherDepartmentName { get; } = otherDepartmentName;
        public FailAfterWrite LateFailure { get; } = lateFailure;

        public async Task DeleteFixture(Guid employeeId)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            context.Employees.Remove(await context.Employees.SingleAsync(employee => employee.Id == employeeId));
            await context.SaveChangesAsync();
        }

        public async Task<EmployeePayComponent[]> Items(Guid employeeId)
        {
            await using var scope = app.Services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().EmployeePayComponents
                .IgnoreQueryFilters().AsNoTracking().Where(item => item.EmployeeId == employeeId).ToArrayAsync();
        }

        public static async Task<Fixture> Start()
        {
            var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
            var lateFailure = new FailAfterWrite();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:SecretKey"] = "a-test-signing-key-with-at-least-32-characters", ["Jwt:Issuer"] = "AuthTests", ["Jwt:Audience"] = "AuthTests" });
            builder.Logging.ClearProviders();
            builder.Configuration.AddInMemoryCollection(PayrollTestConfiguration.Values);
            builder.Services.AddPresentation(builder.Configuration);
            builder.Services.AddApplication(builder.Configuration);
            builder.Services.AddInfrastructure(builder.Configuration);
            builder.Services.AddControllers().AddApplicationPart(typeof(EmployeesController).Assembly);
            builder.Services.AddScoped(_ => new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).AddInterceptors(lateFailure).Options);
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            var app = builder.Build();
            app.UseExceptionHandler();
            app.UseAuthentication(); app.UseAuthorization(); app.MapControllers();
            await using (var scope = app.Services.CreateAsyncScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                await context.Database.EnsureCreatedAsync();
                await EmployeeSeed.SeedAsync(context);
            }
            await app.StartAsync();
            var client = new HttpClient { BaseAddress = new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single()) };
            await AuthTestClient.AsHr(app, client);
            using var departments = JsonDocument.Parse(await client.GetStringAsync("/departments"));
            var input = new EmployeeWriteRequest("Edit fixture", "edit@example.test", "Engineer", departments.RootElement[0].GetProperty("id").GetGuid(),
                "2020-01-01", "10000.00", "Active", []);
            return new(app, connection, client, input, departments.RootElement[1].GetProperty("id").GetGuid(), departments.RootElement[1].GetProperty("name").GetString()!, lateFailure);
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await app.StopAsync();
            await app.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
