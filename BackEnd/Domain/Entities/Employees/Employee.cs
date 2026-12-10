using Domain.Common;

namespace Domain.Entities.Employees;

public enum EmployeeStatus { Active, Inactive }

public sealed class Employee : BaseEntity
{
    private Employee() { }
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string JobTitle { get; private set; } = string.Empty;
    public string Department { get; private set; } = string.Empty;
    public DateOnly HireDate { get; private set; }
    public decimal BaseMonthlySalary { get; private set; }
    public EmployeeStatus Status { get; private set; }
    public IReadOnlyCollection<EmployeeAllowance> Allowances => _allowances.AsReadOnly();
    public IReadOnlyCollection<EmployeeDeduction> Deductions => _deductions.AsReadOnly();
    private readonly List<EmployeeAllowance> _allowances = [];
    private readonly List<EmployeeDeduction> _deductions = [];

    public static Result<Employee> Create(EmployeeInput input, DateOnly today)
    {
        var errors = EmployeeValidation.Validate(input, today);
        if (errors.Length > 0) return Result.Failure<Employee>(new ValidationError(errors));
        var employee = new Employee
        {
            Id = Guid.NewGuid(), FullName = input.FullName!.Trim(), Email = input.Email!.Trim(),
            JobTitle = input.JobTitle!.Trim(), Department = input.Department!.Trim(),
            HireDate = input.HireDate, BaseMonthlySalary = input.BaseMonthlySalary, Status = input.Status
        };
        employee._allowances.AddRange(input.Allowances!.Select(item => new EmployeeAllowance(employee.Id, item.TypeId, item.Amount)));
        employee._deductions.AddRange(input.Deductions!.Select(item => new EmployeeDeduction(employee.Id, item.TypeId, item.Amount)));
        return employee;
    }
}
