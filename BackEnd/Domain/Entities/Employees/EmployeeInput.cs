namespace Domain.Entities.Employees;

public sealed record EmployeeItemInput(Guid TypeId, decimal Amount);

public sealed record EmployeeInput(string? FullName, string? Email, string? JobTitle, string? Department,
    DateOnly HireDate, decimal BaseMonthlySalary, EmployeeStatus Status,
    IReadOnlyList<EmployeeItemInput>? Allowances, IReadOnlyList<EmployeeItemInput>? Deductions);
