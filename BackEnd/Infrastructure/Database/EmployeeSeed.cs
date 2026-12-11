using Domain.Entities.Employees;
using Domain.Entities.Departments;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Database;

public static class EmployeeSeed
{
    public static async Task SeedAsync(ApplicationDbContext context, CancellationToken cancellationToken = default)
    {
        Department[] departments =
        [
            new() { Id = Guid.Parse("20000000-0000-0000-0000-000000000001"), Name = "Engineering" },
            new() { Id = Guid.Parse("20000000-0000-0000-0000-000000000002"), Name = "Finance" },
            new() { Id = Guid.Parse("20000000-0000-0000-0000-000000000003"), Name = "People" }
        ];
        for (var index = 0; index < departments.Length; index++)
        {
            var sample = departments[index];
            var existing = await context.Departments.IgnoreQueryFilters()
                .FirstOrDefaultAsync(department => department.Id == sample.Id, cancellationToken)
                ?? await context.Departments.IgnoreQueryFilters().FirstOrDefaultAsync(
                    department => department.Name.ToUpper() == sample.Name.ToUpper(), cancellationToken);
            if (existing is null) context.Departments.Add(sample);
            else departments[index] = existing;
        }
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        Employee[] samples =
        [
            Sample("10000000-0000-0000-0000-000000000001", new("Alice Morgan",
                "alice.morgan@example.test", "Software Engineer", departments[0].Id,
                new(2024, 1, 15), 10000m, EmployeeStatus.Active, [])),
            Sample("10000000-0000-0000-0000-000000000002", new("Omar Hassan",
                "omar.hassan@example.test", "Payroll Specialist", departments[1].Id,
                new(2023, 6, 1), 12500.50m, EmployeeStatus.Active, [])),
            Sample("10000000-0000-0000-0000-000000000003", new("Maya Patel",
                "maya.patel@example.test", "People Coordinator", departments[2].Id,
                new(2022, 9, 12), 8500m, EmployeeStatus.Inactive, []))
        ];
        Employee Sample(string id, EmployeeInput input)
        {
            var employee = Employee.Create(input, today).Value;
            employee.Id = Guid.Parse(id);
            return employee;
        }
        foreach (var employee in samples)
        {
            // Seed-only lookup includes deleted rows so an opt-in rerun never restores a removed sample.
            if (!await context.Employees.IgnoreQueryFilters().AnyAsync(existing => existing.Id == employee.Id
                || existing.Email.ToUpper() == employee.Email.ToUpper(), cancellationToken))
                context.Employees.Add(employee);
        }
        await context.SaveChangesAsync(cancellationToken);
    }
}
