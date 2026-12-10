using Domain.Payroll;
using Xunit;

namespace Unit.Tests;

public class PayrollCalculatorTests
{
    internal static readonly PayrollRules Rules = new([new(5000m, 0m), new(10000m, .10m), new(null, .20m)], .05m, null);

    [Fact]
    public void Reference_month_uses_all_allowances_and_deducts_each_amount_once()
    {
        var result = PayrollCalculator.Calculate(10000m, [1000m, 500m], [100m], Rules);
        Assert.Equal(1500m, result.TotalAllowances);
        Assert.Equal(11500m, result.GrossPay);
        Assert.Equal(800m, result.IncomeTax);
        Assert.Equal(500m, result.SocialInsurance);
        Assert.Equal(100m, result.TotalOtherDeductions);
        Assert.Equal(10100m, result.NetPay);
    }

    [Fact]
    public void Optional_cap_limits_the_insurance_deduction_before_rounding()
    {
        var result = PayrollCalculator.Calculate(10000m, [1000m, 500m], [100m], Rules with { SocialInsuranceCap = 400m });
        Assert.Equal(400m, result.SocialInsurance);
        Assert.Equal(10200m, result.NetPay);
    }

    [Theory]
    [InlineData("4999.99", "0.00")]
    [InlineData("5000.00", "0.00")]
    [InlineData("5000.01", "0.00")]
    [InlineData("9999.99", "500.00")]
    [InlineData("10000.00", "500.00")]
    [InlineData("10000.01", "500.00")]
    [InlineData("15000.00", "1500.00")]
    public void Monthly_tax_is_marginal_at_both_thresholds(string gross, string expectedTax)
    {
        var result = PayrollCalculator.Calculate(decimal.Parse(gross, System.Globalization.CultureInfo.InvariantCulture), [], [], Rules);
        Assert.Equal(decimal.Parse(expectedTax, System.Globalization.CultureInfo.InvariantCulture), result.IncomeTax);
    }

    [Fact]
    public void Raw_half_cent_band_contributions_are_summed_before_rounding_tax()
    {
        var rules = new PayrollRules([new(.01m, .5m), new(null, .5m)], 0m, null);
        Assert.Equal(.01m, PayrollCalculator.Calculate(.02m, [], [], rules).IncomeTax);
    }

    [Theory]
    [InlineData(".12344", "12.34")]
    [InlineData(".12345", "12.35")]
    [InlineData(".12346", "12.35")]
    [InlineData("0", "0.00")]
    public void Insurance_rounds_midpoint_away_from_zero_once(string rate, string expected)
    {
        var rules = Rules with { SocialInsuranceRate = decimal.Parse(rate, System.Globalization.CultureInfo.InvariantCulture) };
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture),
            PayrollCalculator.Calculate(100m, [1000m], [], rules).SocialInsurance);
    }

    [Theory]
    [InlineData("399.99", "399.99")]
    [InlineData("400", "400")]
    [InlineData("400.01", "400")]
    [InlineData("0", "0")]
    [InlineData(null, "400")]
    public void Cap_below_equal_above_or_absent_limits_the_deduction(string? cap, string expected)
    {
        var rules = Rules with { SocialInsuranceCap = cap is null ? null : decimal.Parse(cap, System.Globalization.CultureInfo.InvariantCulture) };
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture),
            PayrollCalculator.Calculate(8000m, [1000m], [], rules).SocialInsurance);
    }

    [Fact]
    public void Empty_and_zero_components_are_valid_and_net_is_not_floored()
    {
        Assert.Equal(new PayrollResult(0m, 100m, 0m, 5m, 0m, 95m), PayrollCalculator.Calculate(100m, [], [], Rules));
        Assert.Equal(new PayrollResult(0m, 100m, 0m, 5m, 200m, -105m), PayrollCalculator.Calculate(100m, [0m], [0m, 200m], Rules));
    }

    [Fact]
    public void Displayed_values_reconcile_exactly_including_both_rounded_deductions()
    {
        var result = PayrollCalculator.Calculate(123.45m, [.01m, .02m], [1.01m, 2.02m],
            new([new(null, .1m)], .1m, null));
        Assert.Equal(new PayrollResult(.03m, 123.48m, 12.35m, 12.35m, 3.03m, 95.75m), result);
        Assert.Equal(result.NetPay, result.GrossPay - result.IncomeTax - result.SocialInsurance - result.TotalOtherDeductions);
    }
}
