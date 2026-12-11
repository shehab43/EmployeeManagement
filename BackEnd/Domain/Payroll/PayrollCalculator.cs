namespace Domain.Payroll;

public sealed record PayrollTaxBand(decimal? UpperBound, decimal Rate);
public sealed record PayrollRules(IReadOnlyList<PayrollTaxBand> TaxBrackets, decimal SocialInsuranceRate, decimal? SocialInsuranceCap);
public sealed record PayrollResult(decimal TotalAllowances, decimal GrossPay, decimal IncomeTax,
    decimal SocialInsurance, decimal TotalOtherDeductions, decimal NetPay);

public static class PayrollCalculator
{
    public static PayrollResult Calculate(decimal baseMonthlySalary, IReadOnlyList<decimal> allowances,
        IReadOnlyList<decimal> deductions, PayrollRules rules)
    {
        var totalAllowances = allowances.Sum();
        var gross = baseMonthlySalary + totalAllowances;
        var otherDeductions = deductions.Sum();
        var rawTax = 0m;
        var lowerBound = 0m;
        foreach (var band in rules.TaxBrackets)
        {
            rawTax += Math.Max(0m, Math.Min(gross, band.UpperBound ?? gross) - lowerBound) * band.Rate;
            if (band.UpperBound is null || gross <= band.UpperBound) break;
            lowerBound = band.UpperBound.Value;
        }
        var tax = Math.Round(rawTax, 2, MidpointRounding.AwayFromZero);
        var rawInsurance = baseMonthlySalary * rules.SocialInsuranceRate;
        if (rules.SocialInsuranceCap is { } cap) rawInsurance = Math.Min(rawInsurance, cap);
        var insurance = Math.Round(rawInsurance, 2, MidpointRounding.AwayFromZero);
        return new(totalAllowances, gross, tax, insurance, otherDeductions, gross - tax - insurance - otherDeductions);
    }
}
