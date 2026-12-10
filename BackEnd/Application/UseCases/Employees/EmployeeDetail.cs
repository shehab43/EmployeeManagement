using Domain.Entities.Employees;

namespace Application.UseCases.Employees;

public sealed record EmployeeItemDetail(Guid TypeId, string TypeName, decimal Amount);
public sealed record EmployeeDetail(Guid Id, string FullName, string Email, string JobTitle, string Department,
    DateOnly HireDate, decimal BaseMonthlySalary, string Status,
    IReadOnlyList<EmployeeItemDetail> Allowances, IReadOnlyList<EmployeeItemDetail> Deductions)
{
    public static EmployeeDetail From(Employee employee, IReadOnlyList<AllowanceType>? allowances = null,
        IReadOnlyList<DeductionType>? deductions = null) => new(employee.Id, employee.FullName, employee.Email,
        employee.JobTitle, employee.Department, employee.HireDate, employee.BaseMonthlySalary, employee.Status.ToString(),
        employee.Allowances.Select(item => new EmployeeItemDetail(item.AllowanceTypeId,
            allowances is null ? item.AllowanceType.Name : allowances.Single(type => type.Id == item.AllowanceTypeId).Name, item.Amount))
            .OrderBy(item => item.TypeName).ThenBy(item => item.TypeId).ToArray(),
        employee.Deductions.Select(item => new EmployeeItemDetail(item.DeductionTypeId,
            deductions is null ? item.DeductionType.Name : deductions.Single(type => type.Id == item.DeductionTypeId).Name, item.Amount))
            .OrderBy(item => item.TypeName).ThenBy(item => item.TypeId).ToArray());
}
