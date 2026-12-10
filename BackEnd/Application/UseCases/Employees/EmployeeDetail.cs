using Domain.Entities.Employees;
using Domain.Entities.Departments;

namespace Application.UseCases.Employees;

public sealed record EmployeePayComponentDetail(Guid PayComponentTypeId, string PayComponentTypeName, PayComponentKind Kind, decimal Amount);
public sealed record EmployeeDetail(Guid Id, string FullName, string Email, string JobTitle, Guid DepartmentId, string DepartmentName,
    DateOnly HireDate, decimal BaseMonthlySalary, string Status, IReadOnlyList<EmployeePayComponentDetail> PayComponents)
{
    public static EmployeeDetail From(Employee employee, Department? department = null, IReadOnlyList<PayComponentType>? types = null) =>
        new(employee.Id, employee.FullName, employee.Email, employee.JobTitle, employee.DepartmentId,
            (department ?? employee.Department).Name, employee.HireDate, employee.BaseMonthlySalary, employee.Status.ToString(),
            employee.PayComponents.Select(item =>
            {
                var type = types is null ? item.PayComponentType : types.Single(type => type.Id == item.PayComponentTypeId);
                return new EmployeePayComponentDetail(type.Id, type.Name, type.Kind, item.Amount);
            }).OrderBy(item => item.Kind).ThenBy(item => item.PayComponentTypeName).ThenBy(item => item.PayComponentTypeId).ToArray());
}
