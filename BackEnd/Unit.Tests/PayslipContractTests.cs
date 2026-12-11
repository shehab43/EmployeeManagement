using Web.Api.Contracts.Employees;
using Xunit;

namespace Unit.Tests;

public class PayslipContractTests
{
    [Theory]
    [InlineData("0001-01", 1, 1)]
    [InlineData("2026-12", 2026, 12)]
    [InlineData("9999-12", 9999, 12)]
    public void Valid_month_preserves_calendar_period(string month, int year, int monthNumber)
    {
        var id = Guid.NewGuid(); var parsed = new EmployeePayslipRequest(month).ToQuery(id);
        Assert.True(parsed.IsSuccess); Assert.Equal(id, parsed.Value.Id);
        Assert.Equal(new DateOnly(year, monthNumber, 1), parsed.Value.Month);
    }

    [Fact]
    public void Response_money_is_invariant_exact_two_decimal_strings_including_SQL_limit()
    {
        var originalCulture = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new("fr-FR");
            var id = Guid.NewGuid();
            var payslip = new Application.UseCases.Employees.Queries.GetEmployeePayslip.EmployeePayslip(id, "Alex", new(2026, 12, 1),
                9999999999999999.99m, [new(Guid.NewGuid(), "Housing", .01m)], [new(Guid.NewGuid(), "Loan", .02m)],
                new(.01m, 10000000000000000m, 1999999999998900m, 500000000000000m, .02m, 7500000000001099.98m));
            var response = EmployeePayslipResponse.From(payslip);
            using var json = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(response, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)));
            var root = json.RootElement;
            Assert.Equal("9999999999999999.99", root.GetProperty("baseMonthlySalary").GetString());
            Assert.Equal("10000000000000000.00", root.GetProperty("grossPay").GetString());
            Assert.Equal("1999999999998900.00", root.GetProperty("incomeTax").GetString());
            Assert.Equal("500000000000000.00", root.GetProperty("socialInsurance").GetString());
            Assert.Equal("7500000000001099.98", root.GetProperty("netPay").GetString());
            Assert.Equal("0.01", root.GetProperty("allowances")[0].GetProperty("amount").GetString());
            Assert.Equal("0.02", root.GetProperty("deductions")[0].GetProperty("amount").GetString());
            Assert.Equal("2026-12", root.GetProperty("month").GetString());
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = originalCulture; }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("2026-1")]
    [InlineData("2026-00")]
    [InlineData("2026-13")]
    [InlineData("0000-01")]
    [InlineData("10000-01")]
    [InlineData("2026-12-01")]
    [InlineData(" 2026-12")]
    [InlineData("2026-12 ")]
    public void Malformed_or_missing_month_returns_field_validation(string? month)
    {
        var parsed = new EmployeePayslipRequest(month).ToQuery(Guid.NewGuid());
        Assert.True(parsed.IsFailure);
        Assert.Equal("month", parsed.Error.PropertyName);
        Assert.Equal("Payslip.MonthInvalid", parsed.Error.Code);
        Assert.Equal(400, Web.Api.Infrastructure.ProblemDetailsMapper.GetStatusCode(parsed.Error.Type));
    }
}
