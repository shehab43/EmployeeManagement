using System.ComponentModel;
using System.Globalization;
using Application.Abstractions.Pageination;
using Application.UseCases.Employees.Queries.GetEmployees;

namespace Web.Api.Contracts.Employees;

public sealed record EmployeeSummaryResponse(Guid Id, string FullName, string Email, string JobTitle,
    Guid DepartmentId, string DepartmentName, DateOnly HireDate,
    [property: Description("Invariant decimal string with exactly two fractional digits, e.g. 10000.00. Never a JSON number.")]
    string BaseMonthlySalary, string Status);

public sealed record EmployeePageResponse(IReadOnlyList<EmployeeSummaryResponse> Items, int PageNumber,
    int PageCount, bool HasPreviousPage, bool HasNextPage)
{
    public static EmployeePageResponse From(PageinatedList<EmployeeSummary> page) => new(
        page.Items.Select(employee => new EmployeeSummaryResponse(employee.Id, employee.FullName,
            employee.Email, employee.JobTitle, employee.DepartmentId, employee.DepartmentName, employee.HireDate,
            employee.BaseMonthlySalary.ToString("F2", CultureInfo.InvariantCulture), employee.Status)).ToArray(),
        page.PageNumber, page.PageCount, page.HasPreviousPage, page.HasNextPage);
}
