using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Text.Json;
using Application;
using Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Web.Api;
using Web.Api.Controllers;
using Domain.Entities.Employees;
using Infrastructure.Database;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Web.Api.Contracts.Employees;
using System.Globalization;
using Application.UseCases.Employees.Queries.GetEmployees;

internal static class EmployeeCreateTests
{
    public static readonly (string Name, Func<Task> Run)[] Cases =
    [
        ("Employee item schema provides seeded reusable catalogs and constrained relationships", Schema),
        ("HTTP creation, catalogs, validation and current detail use the unified contract", HttpCreate),
        ("Employee money input parses directly to decimal and rejects invalid transport", MoneyInput)
    ];

    public static async Task<int> SqlAcceptance()
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? throw new InvalidOperationException("Explicit acceptance connection required");
        var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString);
        if (connection.InitialCatalog != "EmployeePayroll_Acceptance_20261210_1a2604f" || connection.DataSource != "localhost")
            throw new InvalidOperationException("Only the assigned acceptance database is authorized");
        await using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connectionString).Options, new HttpContextAccessor());
        Check(!(await context.Database.GetPendingMigrationsAsync()).Any(), "Acceptance migrations are pending");
        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            var before = await context.Employees.IgnoreQueryFilters().CountAsync();
            var department = await context.Departments.OrderBy(item => item.Id).FirstAsync();
            var type = await context.PayComponentTypes.OrderBy(item => item.Id).FirstAsync();
            Check(await context.PayComponentTypes.CountAsync() == 4);
            context.Entry(type).Property(item => item.Name).CurrentValue = "Retained catalog label";
            await context.SaveChangesAsync();
            var audit = type.UpdatedOn;
            await EmployeeSeed.SeedAsync(context);
            await EmployeeSeed.SeedAsync(context);
            Check(type.Name == "Retained catalog label" && type.UpdatedOn == audit, "Seed overwrote catalog values or audit");
            Employee New(string email) => Employee.Create(new("SQL creation fixture", email, "Engineer", department.Id,
                new(2020, 1, 1), 9999999999999999.99m, EmployeeStatus.Active, [new(type.Id, 0m)]), new(2026, 12, 10)).Value;
            var first = New("component-acceptance-one@example.test");
            var second = New("component-acceptance-two@example.test");
            context.Employees.AddRange(first, second);
            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();
            var repository = new Infrastructure.Repositorys.EmployeeRepository(context);
            var read = await repository.GetWithItemsAsync(first.Id);
            Check(read?.BaseMonthlySalary == 9999999999999999.99m && read.PayComponents.Single().Amount == 0m);
            Check(await repository.ExistsByEmailAsync(" COMPONENT-ACCEPTANCE-ONE@example.test "), "Entity email lookup lost trimming/case-insensitivity");
            Check(!await repository.ExistsByEmailAsync("component-acceptance-one@example.test", first.Id), "Entity email lookup did not exclude self");
            var pageResult = await new GetEmployeesQueryHandler(repository).Handle(new GetEmployeesQuery(1, 10, "  sql CREATION  "), default);
            var page = pageResult.Value;
            Check(page.Items.Count == 2 && page.Items.All(item => item.DepartmentId == department.Id), "Entity employee paging lost filtering/projection");
            Check(!context.ChangeTracker.Entries().Any(), "Current detail read tracks entities");
            var duplicate = New("component-acceptance-duplicate@example.test");
            context.Employees.Add(duplicate);
            context.Entry(duplicate.PayComponents.Single()).Property(item => item.EmployeeId).CurrentValue = first.Id;
            try { await context.SaveChangesAsync(); throw new InvalidOperationException("Active component duplicate accepted"); }
            catch (DbUpdateException error)
            {
                var mapped = EmployeeConstraintErrors.From(error);
                Check(mapped?.Code == "Employee.ItemDuplicate" && mapped.PropertyName == "payComponents", "Component conflict lost its field path");
            }
            context.ChangeTracker.Clear();
            Check(!await context.Employees.AnyAsync(employee => employee.Id == duplicate.Id), "Failed graph save left a partial employee");
            var deleted = await context.Employees.SingleAsync(employee => employee.Id == first.Id);
            context.Employees.Remove(deleted);
            await context.SaveChangesAsync(); context.ChangeTracker.Clear();
            Check(await repository.GetWithItemsAsync(first.Id) is null);
            Check(!await repository.ExistsByEmailAsync("component-acceptance-one@example.test"), "Entity email precheck bypassed soft-delete filters");
            var emailReuse = New(" COMPONENT-ACCEPTANCE-ONE@example.test ");
            context.Employees.Add(emailReuse);
            try { await context.SaveChangesAsync(); throw new InvalidOperationException("Deleted email reused"); }
            catch (DbUpdateException error) { Check(EmployeeConstraintErrors.From(error)?.Code == "Employee.EmailNotUnique"); }
            context.ChangeTracker.Clear();
            async Task Constraint(FormattableString sql)
            {
                try { await context.Database.ExecuteSqlInterpolatedAsync(sql); throw new InvalidOperationException("Constraint accepted invalid data"); }
                catch (Microsoft.Data.SqlClient.SqlException error) when (error.Number is 547 or 2601 or 2627 or 8115) { }
            }
            var itemId = await context.EmployeePayComponents.Where(item => item.EmployeeId == second.Id).Select(item => item.Id).SingleAsync();
            await Constraint($"UPDATE EmployeePayComponents SET Amount = -0.01 WHERE Id = {itemId}");
            var missing = Guid.NewGuid();
            await Constraint($"UPDATE EmployeePayComponents SET PayComponentTypeId = {missing} WHERE Id = {itemId}");
            await Constraint($"UPDATE EmployeePayComponents SET EmployeeId = {missing} WHERE Id = {itemId}");
            await Constraint($"UPDATE EmployeePayComponents SET Amount = 10000000000000000 WHERE Id = {itemId}");
            await Constraint($"UPDATE PayComponentTypes SET Name = 'housing' WHERE Id = {type.Id}");
            await Constraint($"UPDATE PayComponentTypes SET Kind = 'Unknown' WHERE Id = {type.Id}");
            await Constraint($"UPDATE PayComponentTypes SET Name = 'Income tax' WHERE Id = {type.Id}");
            await Constraint($"UPDATE PayComponentTypes SET Name = 'social INSURANCE' WHERE Id = {type.Id}");
            await Constraint($"DELETE FROM PayComponentTypes WHERE Id = {type.Id}");
            Check(await context.Employees.IgnoreQueryFilters().CountAsync() == before + 2);
            Console.WriteLine("PASS SQL Server: exact decimal range, zero/shared types, graph atomicity, conflict mapping, reserved deleted email, restricted FKs, active uniqueness, amount/kind/calculated-item constraints and seed retention (fixtures rolled back)");
        }
        finally { await transaction.RollbackAsync(); }
        return 0;
    }

    private static async Task HttpCreate()
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var lateFailure = new FailAfterWrite();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.Configuration.AddInMemoryCollection(PayrollTestConfiguration.Values);
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:SecretKey"] = "a-test-signing-key-with-at-least-32-characters", ["Jwt:Issuer"] = "AuthTests", ["Jwt:Audience"] = "AuthTests" });
        builder.Logging.ClearProviders();
        builder.Services.AddPresentation(builder.Configuration);
        builder.Services.AddApplication(builder.Configuration);
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddControllers().AddApplicationPart(typeof(EmployeesController).Assembly);
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();
        builder.Services.AddScoped(_ => new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).AddInterceptors(lateFailure).Options);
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
            using var client = new HttpClient { BaseAddress = new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single()) };
            await AuthTestClient.AsHr(app, client);
            using var departments = JsonDocument.Parse(await client.GetStringAsync("/departments"));
            Check(departments.RootElement.GetArrayLength() == 3, "Department catalog is unavailable");
            var departmentId = departments.RootElement[0].GetProperty("id").GetGuid();
            using var types = JsonDocument.Parse(await client.GetStringAsync("/pay-component-types"));
            Check(types.RootElement.EnumerateArray().Select(type => type.GetProperty("kind").GetString()).SequenceEqual(new[] { "Allowance", "Allowance", "Deduction", "Deduction" }));
            var allowance = types.RootElement[0].GetProperty("id").GetGuid();
            var deduction = types.RootElement[2].GetProperty("id").GetGuid();
            foreach (var route in new[] { "/departments", "/pay-component-types" })
            {
                using var write = await client.PostAsJsonAsync(route, new { name = "Not permitted" });
                Check((int)write.StatusCode == 405);
            }
            var request = new EmployeeWriteRequest("  Test Creator  ", "creator@example.test", " Engineer ", departmentId,
                "2020-01-01", "9999999999999999.99", "Active", [new(allowance, "0"), new(deduction, "12.34")]);
            using var created = await client.PostAsJsonAsync("/employees", request);
            Check((int)created.StatusCode == 201, "Creation failed");
            Check(created.Headers.Location is not null);
            using var detail = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
            var root = detail.RootElement;
            Check(root.GetProperty("departmentId").GetGuid() == departmentId && root.GetProperty("departmentName").GetString() == "Engineering");
            Check(root.GetProperty("fullName").GetString() == "Test Creator" && root.GetProperty("baseMonthlySalary").GetString() == "9999999999999999.99");
            Check(root.GetProperty("payComponents")[0].GetProperty("amount").GetString() == "0.00");
            Check(root.GetProperty("payComponents")[1].GetProperty("kind").GetString() == "Deduction");
            Check(!root.TryGetProperty("allowances", out _) && !root.TryGetProperty("deductions", out _));
            using var read = JsonDocument.Parse(await client.GetStringAsync(created.Headers.Location));
            Check(read.RootElement.ToString() == root.ToString(), "Read does not match saved inputs");
            using var list = JsonDocument.Parse(await client.GetStringAsync("/employees?search=Test%20Creator"));
            Check(list.RootElement.GetProperty("items").GetArrayLength() == 1);
            async Task Invalid(object body, string field, int status = 400)
            {
                using var response = await client.PostAsJsonAsync("/employees", body);
                using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                Check((int)response.StatusCode == status && response.Content.Headers.ContentType?.MediaType == "application/problem+json", "Unexpected validation status");
                Check(problem.RootElement.GetProperty("errors").TryGetProperty(field, out _), "Missing exact field path: " + field);
            }
            await Invalid(request with { Email = " CREATOR@example.test " }, "email", 409);
            request = request with { Email = "invalid-creator@example.test" };
            await Invalid(request with { DepartmentId = null }, "departmentId");
            await Invalid(request with { DepartmentId = Guid.NewGuid() }, "departmentId");
            await Invalid(request with { PayComponents = null }, "payComponents");
            await Invalid(request with { PayComponents = [new(allowance, "1"), new(allowance, "2")] }, "payComponents[1].payComponentTypeId");
            await Invalid(request with { PayComponents = [new(Guid.NewGuid(), "0")] }, "payComponents[0].payComponentTypeId");
            await Invalid(request with { PayComponents = [null] }, "payComponents[0].payComponentTypeId");
            foreach (var amount in new[] { "-0.01", "0.001", "10000000000000000", "1e3", "1,00", "" })
                await Invalid(request with { PayComponents = [new(allowance, amount)] }, "payComponents[0].amount");
            await Invalid(request with { Email = "bad email" }, "email");
            await Invalid(request with { BaseMonthlySalary = "0" }, "baseMonthlySalary");
            await Invalid(request with { Status = "0" }, "status");
            await Invalid(new { fullName = "Test", email = "a@example.test", jobTitle = "Engineer", departmentId,
                hireDate = "2020-01-01", baseMonthlySalary = 100, status = "Active", payComponents = Array.Empty<object>() }, "baseMonthlySalary");
            using var after = JsonDocument.Parse(await client.GetStringAsync("/employees?search=Creator"));
            Check(after.RootElement.GetProperty("items").GetArrayLength() == 1, "Failed creation leaked a partial employee");
            lateFailure.FailNext = true;
            using var rolledBack = await client.PostAsJsonAsync("/employees", request with { Email = "rollback@example.test" });
            Check((int)rolledBack.StatusCode == 500);
            using var rollbackList = JsonDocument.Parse(await client.GetStringAsync("/employees?search=Test%20Creator"));
            Check(rollbackList.RootElement.GetProperty("items").GetArrayLength() == 1, "Exception after SQL write did not roll back employee and components");
            using var empty = await client.PostAsJsonAsync("/employees", request with { Email = "empty@example.test", PayComponents = [] });
            Check((int)empty.StatusCode == 201);
            using var missing = await client.GetAsync("/employees/" + Guid.NewGuid());
            Check((int)missing.StatusCode == 404);
            using var schema = JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json"));
            Check(schema.RootElement.GetProperty("components").GetProperty("schemas").GetProperty("EmployeePayComponentRequest").GetProperty("properties").GetProperty("amount").GetProperty("type").GetString() == "string");
        }
        finally { await app.StopAsync(); }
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

    private static async Task Schema()
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection).Options, new HttpContextAccessor());
        await context.Database.EnsureCreatedAsync();
        var allowances = await context.Set<PayComponentType>().Where(type => type.Kind == PayComponentKind.Allowance).OrderBy(type => type.Name).ToListAsync();
        var deductions = await context.Set<PayComponentType>().Where(type => type.Kind == PayComponentKind.Deduction).OrderBy(type => type.Name).ToListAsync();
        Check(allowances.Select(type => type.Name).SequenceEqual(new[] { "Housing", "Transport" }));
        Check(deductions.Select(type => type.Name).SequenceEqual(new[] { "Loan repayment", "Other deduction" }));
        var model = context.Model.FindEntityType(typeof(EmployeePayComponent))!;
        Check(model.FindProperty("Amount")!.GetPrecision() == 18 && model.FindProperty("Amount")!.GetScale() == 2);
        Check(model.GetIndexes().Any(index => index.IsUnique && index.GetFilter() == "[IsDeleted] = 0"));
        Check(model.GetForeignKeys().All(key => key.DeleteBehavior == DeleteBehavior.Restrict));
    }

    private static void Check(bool condition, string message = "Employee creation contract failed.") { if (!condition) throw new InvalidOperationException(message); }

    private static Task MoneyInput()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var request = new EmployeeWriteRequest("Alex", "alex@example.test", "Engineer", Guid.Parse("20000000-0000-0000-0000-000000000001"),
                "2020-01-01", "9999999999999999.99", "Active", []);
            Check(request.ToCommand().Value.Input.BaseMonthlySalary == 9999999999999999.99m);
            foreach (var invalid in new[] { "1.001", "1e3", "1,000.00", "NaN", "", "100000000000000000000000000000" })
                Check((request with { BaseMonthlySalary = invalid }).ToCommand().IsFailure);
            Check((request with { HireDate = "01/01/2020" }).ToCommand().IsFailure);
            Check((request with { Status = "0" }).ToCommand().IsFailure);
            Check((request with { Status = null }).ToCommand().IsFailure);
        }
        finally { CultureInfo.CurrentCulture = culture; }
        return Task.CompletedTask;
    }
}
