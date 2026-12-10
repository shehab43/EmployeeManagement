using Domain.Common;

namespace Domain.Entities.Employees;

public static class EmployeeErrors
{
    public static readonly Error Inactive = new("Employee.Inactive", "Currently inactive employees are not eligible for a payslip.", ErrorType.Conflict);
    public static readonly Error NotYetHired = new("Employee.NotYetHired", "The payroll month must be at or after the employee's hire month.", ErrorType.Conflict);
    public static readonly Error NotFound = Error.NotFound("Employee.NotFound", "Employee was not found.");
    public static readonly Error EmailNotUnique = new("Employee.EmailNotUnique", "This email address is already in use.", ErrorType.Conflict, "email");
    public static readonly Error ItemDuplicate = new("Employee.ItemDuplicate", "Each pay component type may appear only once per employee.", ErrorType.Conflict, "payComponents");
}
