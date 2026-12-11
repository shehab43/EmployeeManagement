using System.Globalization;
using System.Text.Json;
using Application;
using Application.Abstractions.Persistence;
using Domain.Entities.Employees;
using Infrastructure;
using Infrastructure.Database;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Web.Api;
using Web.Api.Controllers;

internal static class EmployeePayslipApiTests
{
    public static readonly (string Name, Func<Task> Run)[] Cases =
    [
        ("HTTP payslip uses current catalog kinds/full-month amounts and never saves", HttpPayslip)
    ];

    private static async Task HttpPayslip()
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.Configuration.AddInMemoryCollection(PayrollTestConfiguration.Values);
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:SecretKey"] = "a-test-signing-key-with-at-least-32-characters", ["Jwt:Issuer"] = "AuthTests", ["Jwt:Audience"] = "AuthTests" });
        builder.Logging.ClearProviders();
        builder.Services.AddPresentation(builder.Configuration);
        builder.Services.AddApplication(builder.Configuration);
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddControllers().AddApplicationPart(typeof(EmployeesController).Assembly);
        builder.Services.AddEndpointsApiExplorer(); builder.Services.AddSwaggerGen();
        builder.Services.AddScoped(_ => new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options);
        builder.Services.AddScoped<ITransactionManager, NoPersistence>();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var app = builder.Build();
        app.UseExceptionHandler(); app.UseSwagger(); app.UseAuthentication(); app.UseAuthorization(); app.MapControllers();
        Guid firstId, lastId, inactiveId, deletedId;
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await context.Database.EnsureCreatedAsync(); await EmployeeSeed.SeedAsync(context);
            var department = await context.Departments.FirstAsync();
            var types = await context.PayComponentTypes.ToListAsync();
            var transport = types.Single(type => type.Name == "Transport");
            var housing = types.Single(type => type.Name == "Housing");
            var loan = types.Single(type => type.Name == "Loan repayment");
            Employee New(string suffix, int day, EmployeeStatus status) => Employee.Create(new("Payslip " + suffix,
                suffix + "@payslip.test", "Engineer", department.Id, new(2020, 1, day), 10000m, status,
                [new(transport.Id, 1000m), new(loan.Id, 100m), new(housing.Id, 500m)]), new(2026, 12, 11)).Value;
            var first = New("first", 1, EmployeeStatus.Active); var last = New("last", 31, EmployeeStatus.Active);
            var inactive = New("inactive", 1, EmployeeStatus.Inactive); var deleted = New("deleted", 1, EmployeeStatus.Active);
            context.Employees.AddRange(first, last, inactive, deleted); await context.SaveChangesAsync();
            context.EmployeePayComponents.RemoveRange(deleted.PayComponents);
            context.Employees.Remove(deleted); await context.SaveChangesAsync();
            firstId = first.Id; lastId = last.Id; inactiveId = inactive.Id; deletedId = deleted.Id;
            context.ChangeTracker.Clear();
        }
        await app.StartAsync();
        try
        {
            using var client = new HttpClient { BaseAddress = new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single()) };
            await AuthTestClient.AsHr(app, client);
            foreach (var id in new[] { firstId, lastId })
            {
                using var response = await client.GetAsync($"/employees/{id}/payslip?month=2020-01");
                Check((int)response.StatusCode == 200, "Eligible hire month did not calculate");
                using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()); var root = json.RootElement;
                Check(root.GetProperty("employeeId").GetGuid() == id && root.GetProperty("month").GetString() == "2020-01");
                var amounts = new Dictionary<string, string> { ["baseMonthlySalary"] = "10000.00", ["totalAllowances"] = "1500.00",
                    ["grossPay"] = "11500.00", ["incomeTax"] = "800.00", ["socialInsurance"] = "500.00", ["totalOtherDeductions"] = "100.00", ["netPay"] = "10100.00" };
                foreach (var pair in amounts) Check(root.GetProperty(pair.Key).GetString() == pair.Value, pair.Key + " mismatch");
                var allowances = root.GetProperty("allowances"); var deductions = root.GetProperty("deductions");
                Check(allowances.GetArrayLength() == 2 && deductions.GetArrayLength() == 1, "Kind grouping duplicated or omitted items");
                Check(allowances[0].GetProperty("payComponentTypeName").GetString() == "Housing" && allowances[0].GetProperty("amount").GetString() == "500.00");
                Check(allowances[1].GetProperty("payComponentTypeName").GetString() == "Transport" && allowances[1].GetProperty("amount").GetString() == "1000.00");
                Check(deductions[0].GetProperty("payComponentTypeName").GetString() == "Loan repayment" && deductions[0].GetProperty("amount").GetString() == "100.00");
                decimal Money(string name) => decimal.Parse(root.GetProperty(name).GetString()!, CultureInfo.InvariantCulture);
                Check(Money("grossPay") - Money("incomeTax") - Money("socialInsurance") - Money("totalOtherDeductions") == Money("netPay"));
            }
            async Task Problem(string url, int status, string code, string? field = null)
            {
                using var response = await client.GetAsync(url); using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                Check((int)response.StatusCode == status && response.Content.Headers.ContentType?.MediaType == "application/problem+json");
                Check(json.RootElement.GetProperty("code").GetString() == code);
                if (field is not null) Check(json.RootElement.GetProperty("errors").TryGetProperty(field, out _));
            }
            foreach (var suffix in new[] { "", "?month=", "?month=2020-1", "?month=0000-01", "?month=2020-13", "?month=2020-01-01", "?month=%202020-01", "?month=2020-01%20" })
                await Problem($"/employees/{Guid.NewGuid()}/payslip{suffix}", 400, "Payslip.MonthInvalid", "month");
            await Problem($"/employees/{Guid.NewGuid()}/payslip?month=2020-01", 404, "Employee.NotFound");
            await Problem($"/employees/{deletedId}/payslip?month=2019-12", 404, "Employee.NotFound");
            await Problem($"/employees/{inactiveId}/payslip?month=2019-12", 409, "Employee.Inactive");
            await Problem($"/employees/{inactiveId}/payslip?month=2020-01", 409, "Employee.Inactive");
            await Problem($"/employees/{firstId}/payslip?month=2019-12", 409, "Employee.NotYetHired");
            using var future = await client.GetAsync($"/employees/{firstId}/payslip?month=9999-12"); Check((int)future.StatusCode == 200);
            using var malformedId = await client.GetAsync("/employees/not-a-guid/payslip?month=2020-01"); Check((int)malformedId.StatusCode == 400);
            using var schema = JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json"));
            var properties = schema.RootElement.GetProperty("components").GetProperty("schemas").GetProperty("EmployeePayslipResponse").GetProperty("properties");
            foreach (var property in new[] { "baseMonthlySalary", "totalAllowances", "grossPay", "incomeTax", "socialInsurance", "totalOtherDeductions", "netPay" })
                Check(properties.GetProperty(property).GetProperty("type").GetString() == "string");
        }
        finally { await app.StopAsync(); }
    }

    private static void Check(bool condition, string message = "Payslip contract mismatch")
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class NoPersistence : ITransactionManager
    {
        public bool HasActiveTransaction => throw new InvalidOperationException("Payslip accessed write transaction");
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException("Payslip saved changes");
        public void DiscardChanges() => throw new InvalidOperationException("Payslip discarded changes");
        public Task<ITransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException("Payslip opened transaction");
    }
}
