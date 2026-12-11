using Domain.Common;

namespace Domain.Payroll;

public static class PayslipErrors
{
    public static readonly Error MonthInvalid = new("Payslip.MonthInvalid", "Enter a valid payroll month in yyyy-MM format.", ErrorType.Validation, "month");
}
