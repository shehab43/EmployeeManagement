using Domain.Entities.Employees;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Database;

public static class EmployeeSeed
{
    public static async Task SeedAsync(ApplicationDbContext context, CancellationToken cancellationToken = default)
    {
        Employee[] samples =
        [
            new() { Id = Guid.Parse("10000000-0000-0000-0000-000000000001"), FullName = "Alice Morgan",
                Email = "alice.morgan@example.test", JobTitle = "Software Engineer", Department = "Engineering",
                HireDate = new(2024, 1, 15), BaseMonthlySalary = 10000m, Status = EmployeeStatus.Active },
            new() { Id = Guid.Parse("10000000-0000-0000-0000-000000000002"), FullName = "Omar Hassan",
                Email = "omar.hassan@example.test", JobTitle = "Payroll Specialist", Department = "Finance",
                HireDate = new(2023, 6, 1), BaseMonthlySalary = 12500.50m, Status = EmployeeStatus.Active },
            new() { Id = Guid.Parse("10000000-0000-0000-0000-000000000003"), FullName = "Maya Patel",
                Email = "maya.patel@example.test", JobTitle = "People Coordinator", Department = "People",
                HireDate = new(2022, 9, 12), BaseMonthlySalary = 8500m, Status = EmployeeStatus.Inactive }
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
}
