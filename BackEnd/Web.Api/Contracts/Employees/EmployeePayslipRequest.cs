using System.ComponentModel;
using System.Globalization;
using System.Text.RegularExpressions;
using Application.UseCases.Employees.Queries.GetEmployeePayslip;
using Domain.Common;

namespace Web.Api.Contracts.Employees;

public sealed record EmployeePayslipRequest(
    [property: Description("Required payroll month, strictly yyyy-MM with year 0001–9999 and month 01–12.")] string? Month)
{
    private static readonly Regex MonthPattern = new(@"^[0-9]{4}-(?:0[1-9]|1[0-2])$", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    public Result<GetEmployeePayslipQuery> ToQuery(Guid id) => Month is not null && MonthPattern.IsMatch(Month)
        && DateOnly.TryParseExact(Month + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month)
        ? new GetEmployeePayslipQuery(id, month)
        : Result.Failure<GetEmployeePayslipQuery>(new Error("Payslip.MonthInvalid", "Enter a valid payroll month in yyyy-MM format.", ErrorType.Validation, "month"));
}
