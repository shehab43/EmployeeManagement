using Domain.Common;

namespace Domain.Entities.Employees;

public static class EmployeeErrors
{
    public static readonly Error NotFound = Error.NotFound("Employee.NotFound", "Employee was not found.");
    public static readonly Error EmailNotUnique = new("Employee.EmailNotUnique", "This email address is already in use.", ErrorType.Conflict, "email");
    public static readonly Error ItemDuplicate = Error.Confilct("Employee.ItemDuplicate", "Each item type may appear only once per employee.");
}
