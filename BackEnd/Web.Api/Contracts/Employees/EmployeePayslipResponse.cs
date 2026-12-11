using System.ComponentModel;
using System.Globalization;
using Application.UseCases.Employees.Queries.GetEmployeePayslip;

namespace Web.Api.Contracts.Employees;

public sealed record PayslipItemResponse(Guid PayComponentTypeId, string PayComponentTypeName,
    [property: Description("Invariant decimal string with exactly two fractional digits.")] string Amount);

public sealed record EmployeePayslipResponse(Guid EmployeeId, string FullName,
    [property: Description("Payroll month in yyyy-MM; current inputs, not historical data.")] string Month,
    [property: Description("Invariant decimal string with exactly two fractional digits.")] string BaseMonthlySalary,
    IReadOnlyList<PayslipItemResponse> Allowances, IReadOnlyList<PayslipItemResponse> Deductions,
    [property: Description("Invariant decimal string with exactly two fractional digits.")] string TotalAllowances,
    [property: Description("Invariant decimal string with exactly two fractional digits.")] string GrossPay,
    [property: Description("Invariant decimal string with exactly two fractional digits.")] string IncomeTax,
    [property: Description("Invariant decimal string with exactly two fractional digits.")] string SocialInsurance,
    [property: Description("Invariant decimal string with exactly two fractional digits.")] string TotalOtherDeductions,
    [property: Description("Invariant decimal string with exactly two fractional digits; may be negative.")] string NetPay)
{
    public static EmployeePayslipResponse From(EmployeePayslip payslip)
    {
        static string Money(decimal value) => value.ToString("F2", CultureInfo.InvariantCulture);
        static PayslipItemResponse[] Items(IReadOnlyList<PayslipItem> items) => items.Select(item =>
            new PayslipItemResponse(item.PayComponentTypeId, item.PayComponentTypeName, Money(item.Amount))).ToArray();
        return new(payslip.EmployeeId, payslip.FullName, payslip.Month.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            Money(payslip.BaseMonthlySalary), Items(payslip.Allowances), Items(payslip.Deductions), Money(payslip.Totals.TotalAllowances),
            Money(payslip.Totals.GrossPay), Money(payslip.Totals.IncomeTax), Money(payslip.Totals.SocialInsurance),
            Money(payslip.Totals.TotalOtherDeductions), Money(payslip.Totals.NetPay));
    }
}
