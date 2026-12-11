namespace Domain.Entities.Employees;

public sealed record EmployeeSummary(Guid Id, string FullName, string Email, string JobTitle,
    Guid DepartmentId, string DepartmentName, DateOnly HireDate, decimal BaseMonthlySalary, string Status);
