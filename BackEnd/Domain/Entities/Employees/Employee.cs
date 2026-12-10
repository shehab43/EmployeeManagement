namespace Domain.Entities.Employees;

public enum EmployeeStatus { Active, Inactive }

public sealed class Employee : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public Guid DepartmentId { get; set; }
    public Domain.Entities.Departments.Department Department { get; set; } = null!;
    public DateOnly HireDate { get; set; }
    public decimal BaseMonthlySalary { get; set; }
    public EmployeeStatus Status { get; set; }
}
