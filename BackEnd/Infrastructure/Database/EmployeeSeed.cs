using Domain.Entities.Employees;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Database;

public static class EmployeeSeed
{
    public static async Task SeedAsync(ApplicationDbContext context, CancellationToken cancellationToken = default)
    {
        Employee[] samples =
        [
            Sample("10000000-0000-0000-0000-000000000001", "Alice Morgan", "alice.morgan@example.test", "Software Engineer", "Engineering", new(2024, 1, 15), 10000m, EmployeeStatus.Active),
            Sample("10000000-0000-0000-0000-000000000002", "Omar Hassan", "omar.hassan@example.test", "Payroll Specialist", "Finance", new(2023, 6, 1), 12500.50m, EmployeeStatus.Active),
            Sample("10000000-0000-0000-0000-000000000003", "Maya Patel", "maya.patel@example.test", "People Coordinator", "People", new(2022, 9, 12), 8500m, EmployeeStatus.Inactive)
        ];
        foreach (var employee in samples)
        {
            // Seed-only lookup includes deleted rows so an opt-in rerun never restores a removed sample.
            if (!await context.Employees.IgnoreQueryFilters().AnyAsync(existing => existing.Id == employee.Id
                || existing.Email.ToUpper() == employee.Email.ToUpper(), cancellationToken))
                context.Employees.Add(employee);
        }
        await context.SaveChangesAsync(cancellationToken);
    }

    private static Employee Sample(string id, string name, string email, string title, string department,
        DateOnly hireDate, decimal salary, EmployeeStatus status)
    {
        var employee = Employee.Create(new(name, email, title, department, hireDate, salary, status, [], []),
            DateOnly.FromDateTime(DateTime.UtcNow)).Value;
        employee.Id = Guid.Parse(id);
        return employee;
    }
}
