using Application.UseCases.Employees.Queries.GetEmployees;
using Domain.Entities.Departments;
using Domain.Entities.Employees;
using Infrastructure.Database;
using Infrastructure.Repositorys;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

internal static class EmployeeListQueryTests
{
    public static readonly (string Name, Func<Task> Run)[] Cases =
    [
        ("Projected list trims search, ignores case and pages in ID order", Search),
        ("Projected list accepts null search", () => BlankSearch(null, 3)),
        ("Projected list accepts whitespace search", () => BlankSearch("  ", 3)),
        ("Projected list returns an empty unmatched page", () => BlankSearch("missing", 0)),
        ("Projected list and pagination propagate cancellation", Cancelled)
    ];

    private static async Task Search()
    {
        await WithEmployees(async handler =>
        {
            var result = await handler.Handle(new(2, 1, "  aLiCe  "), default);
            Check(result.IsSuccess && result.Value.Items.Single().FullName == "Alice Jones");
            Check(result.Value.PageCount == 2 && result.Value.HasPreviousPage && !result.Value.HasNextPage);
            Check(result.Value.Items.Single().DepartmentName == "Engineering");
        });
    }

    private static async Task BlankSearch(string? search, int count)
    {
        await WithEmployees(async handler =>
        {
            var result = await handler.Handle(new(1, 20, search), default);
            Check(result.Value.Items.Count == count);
            Check(!result.Value.HasNextPage && !result.Value.HasPreviousPage);
        });
    }

    private static async Task Cancelled()
    {
        await WithEmployees(async handler =>
        {
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();
            try { await handler.Handle(new(), cancellation.Token); }
            catch (OperationCanceledException) { return; }
            throw new InvalidOperationException("List ignored cancellation.");
        });
    }

    private static async Task WithEmployees(Func<GetEmployeesQueryHandler, Task> run)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var context = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options, new HttpContextAccessor());
        await context.Database.EnsureCreatedAsync();
        var department = new Department { Id = Guid.NewGuid(), Name = "Engineering" };
        context.Departments.Add(department);
        Employee New(int number, string name)
        {
            var employee = Employee.Create(new(name, $"employee{number}@example.test", "Engineer", department.Id,
                new(2020, 1, 1), 10000m, EmployeeStatus.Active, []), new(2026, 12, 11)).Value;
            employee.Id = Guid.Parse($"00000000-0000-0000-0000-{number:000000000000}");
            return employee;
        }
        context.Employees.AddRange(New(3, "Alice Jones"), New(1, "ALICE Smith"), New(2, "Bob Green"));
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        await run(new GetEmployeesQueryHandler(new EmployeeRepository(context)));
        Check(!context.ChangeTracker.Entries().Any());
    }

    private static void Check(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Projected list regression failed.");
    }
}
