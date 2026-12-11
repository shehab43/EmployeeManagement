using Domain.Common;

namespace Domain.Entities.Employees;

public static class EmployeeErrors
{
    public static readonly Error Inactive = new("Employee.Inactive", "Currently inactive employees are not eligible for a payslip.", ErrorType.Conflict);
    public static readonly Error NotYetHired = new("Employee.NotYetHired", "The payroll month must be at or after the employee's hire month.", ErrorType.Conflict);
    public static readonly Error NotFound = Error.NotFound("Employee.NotFound", "Employee was not found.");
    public static readonly Error EmailNotUnique = new("Employee.EmailNotUnique", "This email address is already in use.", ErrorType.Conflict, "email");
    public static readonly Error ItemDuplicate = new("Employee.ItemDuplicate", "Each pay component type may appear only once per employee.", ErrorType.Conflict, "payComponents");
    public static readonly Error InputRequired = new("Employee.InputInvalid", "Employee input is required.", ErrorType.Validation, "input");
    public static Error InvalidText(string field, int limit) => new("Employee.InvalidText", $"Enter {field} with 1 to {limit} characters.", ErrorType.Validation, field);
    public static readonly Error EmailInvalid = new("Employee.EmailInvalid", "Enter a valid email address.", ErrorType.Validation, "email");
    public static readonly Error DepartmentRequired = new("Employee.DepartmentRequired", "Select a department.", ErrorType.Validation, "departmentId");
    public static readonly Error DepartmentUnavailable = new("Employee.DepartmentUnavailable", "Select an available department.", ErrorType.Validation, "departmentId");
    public static readonly Error HireDateInvalid = new("Employee.HireDateInvalid", "Hire date is required and cannot be in the future (UTC).", ErrorType.Validation, "hireDate");
    public static readonly Error SalaryInvalid = new("Employee.SalaryInvalid", "Enter a positive salary within decimal(18,2), with at most two decimal places.", ErrorType.Validation, "baseMonthlySalary");
    public static readonly Error StatusInvalid = new("Employee.StatusInvalid", "Select Active or Inactive.", ErrorType.Validation, "status");
    public static readonly Error ItemsRequired = new("Employee.ItemsRequired", "Pay components are required; use an empty array for none.", ErrorType.Validation, "payComponents");
    public static readonly Error ItemRequired = new("Employee.ItemRequired", "An item is required.", ErrorType.Validation);
    public static readonly Error TypeRequired = new("Employee.TypeRequired", "Select a type.", ErrorType.Validation);
    public static readonly Error DuplicateType = new("Employee.ItemDuplicate", "Each type may appear only once per employee.", ErrorType.Validation);
    public static readonly Error AmountInvalid = new("Employee.AmountInvalid", "Enter a non-negative amount within decimal(18,2), with at most two decimal places.", ErrorType.Validation);
    public static readonly Error TypeUnavailable = new("Employee.TypeUnavailable", "Select an available fixed pay component type.", ErrorType.Validation);
    public static readonly Error MoneyInputInvalid = new("Employee.InputInvalid", "Enter an invariant decimal string with at most two decimal places.", ErrorType.Validation);
    public static readonly Error HireDateInputInvalid = new("Employee.InputInvalid", "Enter a date in yyyy-MM-dd format.", ErrorType.Validation);
    public static readonly Error StatusInputInvalid = new("Employee.InputInvalid", "Select Active or Inactive.", ErrorType.Validation);
    public static readonly Error TypeInputRequired = new("Employee.InputInvalid", "Select a type.", ErrorType.Validation);
    public static Error At(Error error, string field) => new(error.Code, error.Description, error.Type, field);
    public static readonly Error PageNumber = new("Employees.PageNumber", "'{PropertyName}' must be greater than or equal to '{ComparisonValue}'.", ErrorType.Validation, "pageNumber");
    public static readonly Error PageSize = new("Employees.PageSize", "'{PropertyName}' must be between {From} and {To}. You entered {PropertyValue}.", ErrorType.Validation, "pageSize");
    public static readonly Error PagingOffset = new("Employees.PagingOffset", "The paging offset is too large.", ErrorType.Validation, "pageNumber");
}
