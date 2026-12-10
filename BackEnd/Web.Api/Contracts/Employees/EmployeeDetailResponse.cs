using System.ComponentModel;
using System.Globalization;
using Application.UseCases.Employees;

namespace Web.Api.Contracts.Employees;

public sealed record EmployeePayComponentResponse(Guid PayComponentTypeId, string PayComponentTypeName, string Kind,
    [property: Description("Invariant decimal string with exactly two fractional digits.")] string Amount);
public sealed record EmployeeDetailResponse(Guid Id, string FullName, string Email, string JobTitle, Guid DepartmentId, string DepartmentName,
    DateOnly HireDate,
    [property: Description("Invariant decimal string with exactly two fractional digits. Never a JSON number.")] string BaseMonthlySalary,
    string Status, IReadOnlyList<EmployeePayComponentResponse> PayComponents)
{
    public static EmployeeDetailResponse From(EmployeeDetail employee) => new(employee.Id, employee.FullName, employee.Email,
        employee.JobTitle, employee.DepartmentId, employee.DepartmentName, employee.HireDate, employee.BaseMonthlySalary.ToString("F2", CultureInfo.InvariantCulture),
        employee.Status, Items(employee.PayComponents));
    private static EmployeePayComponentResponse[] Items(IReadOnlyList<EmployeePayComponentDetail> items) => items.Select(item =>
        new EmployeePayComponentResponse(item.PayComponentTypeId, item.PayComponentTypeName, item.Kind.ToString(), item.Amount.ToString("F2", CultureInfo.InvariantCulture))).ToArray();
}
