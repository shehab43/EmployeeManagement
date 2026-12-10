using System.ComponentModel;
using System.Globalization;
using Application.UseCases.Employees;

namespace Web.Api.Contracts.Employees;

public sealed record EmployeeItemResponse(Guid TypeId, string TypeName,
    [property: Description("Invariant decimal string with exactly two fractional digits.")] string Amount);
public sealed record EmployeeDetailResponse(Guid Id, string FullName, string Email, string JobTitle, string Department,
    DateOnly HireDate,
    [property: Description("Invariant decimal string with exactly two fractional digits. Never a JSON number.")] string BaseMonthlySalary,
    string Status, IReadOnlyList<EmployeeItemResponse> Allowances, IReadOnlyList<EmployeeItemResponse> Deductions)
{
    public static EmployeeDetailResponse From(EmployeeDetail employee) => new(employee.Id, employee.FullName, employee.Email,
        employee.JobTitle, employee.Department, employee.HireDate, employee.BaseMonthlySalary.ToString("F2", CultureInfo.InvariantCulture),
        employee.Status, Items(employee.Allowances), Items(employee.Deductions));
    private static EmployeeItemResponse[] Items(IReadOnlyList<EmployeeItemDetail> items) => items.Select(item =>
        new EmployeeItemResponse(item.TypeId, item.TypeName, item.Amount.ToString("F2", CultureInfo.InvariantCulture))).ToArray();
}
