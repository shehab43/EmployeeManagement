using Domain.Common;

namespace Domain.Entities.Employees;

public enum EmployeeStatus { Active, Inactive }

public sealed class Employee : BaseEntity
{
    private Employee() { }

    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string JobTitle { get; private set; } = string.Empty;
    public Guid DepartmentId { get; private set; }
    public Domain.Entities.Departments.Department Department { get; private set; } = null!;
    public DateOnly HireDate { get; private set; }
    public decimal BaseMonthlySalary { get; private set; }
    public EmployeeStatus Status { get; private set; }
    public EmployeeRole Role { get; private set; } = EmployeeRole.Employee;
    public string? PasswordHash { get; private set; }
    private readonly List<EmployeePayComponent> _payComponents = [];
    public IReadOnlyCollection<EmployeePayComponent> PayComponents => _payComponents.AsReadOnly();

    public void ProvisionCredentials(string passwordHash, EmployeeRole role)
    {
        if (PasswordHash is not null || string.IsNullOrWhiteSpace(passwordHash) || !Enum.IsDefined(role))
            throw new InvalidOperationException("Employee credentials cannot be provisioned.");
        PasswordHash = passwordHash;
        Role = role;
    }

    public Result Update(EmployeeInput input, DateOnly today)
    {
        var errors = EmployeeValidation.Validate(input, today);
        if (errors.Length > 0) return Result.Failure(new ValidationError(errors));
        FullName = input.FullName!.Trim();
        Email = input.Email!.Trim();
        JobTitle = input.JobTitle!.Trim();
        DepartmentId = input.DepartmentId;
        HireDate = input.HireDate;
        BaseMonthlySalary = input.BaseMonthlySalary;
        Status = input.Status;
        var items = input.PayComponents!;
        _payComponents.RemoveAll(existing => !items.Any(item => item.PayComponentTypeId == existing.PayComponentTypeId));
        foreach (var item in items)
        {
            var retained = _payComponents.SingleOrDefault(existing => existing.PayComponentTypeId == item.PayComponentTypeId);
            if (retained is null) _payComponents.Add(new EmployeePayComponent(Id, item.PayComponentTypeId, item.Amount));
            else retained.SetAmount(item.Amount);
        }
        return Result.Success();
    }

    public static Result<Employee> Create(EmployeeInput input, DateOnly today)
    {
        var errors = EmployeeValidation.Validate(input, today);
        if (errors.Length > 0) return Result.Failure<Employee>(new ValidationError(errors));
        var employee = new Employee
        {
            Id = Guid.NewGuid(), FullName = input.FullName!.Trim(), Email = input.Email!.Trim(),
            JobTitle = input.JobTitle!.Trim(), DepartmentId = input.DepartmentId,
            HireDate = input.HireDate, BaseMonthlySalary = input.BaseMonthlySalary, Status = input.Status
        };
        employee._payComponents.AddRange(input.PayComponents!.Select(item =>
            new EmployeePayComponent(employee.Id, item.PayComponentTypeId, item.Amount)));
        return employee;
    }
}
