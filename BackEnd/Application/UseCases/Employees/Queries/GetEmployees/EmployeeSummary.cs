namespace Application.UseCases.Employees.Queries.GetEmployees;

public sealed record EmployeeSummary(Guid Id, string FullName, string Email, string JobTitle,
    Guid DepartmentId, string DepartmentName, DateOnly HireDate, decimal BaseMonthlySalary, string Status);
