namespace Domain.Entities.Employees;

public sealed record EmployeePayComponentInput(Guid PayComponentTypeId, decimal Amount);

public sealed record EmployeeInput(string? FullName, string? Email, string? JobTitle, Guid DepartmentId,
    DateOnly HireDate, decimal BaseMonthlySalary, EmployeeStatus Status,
    IReadOnlyList<EmployeePayComponentInput>? PayComponents);
