using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Web.Api;
using Web.Api.Configuration;
using Xunit;

namespace Unit.Tests;

public class PayrollOptionsTests
{
    private static Dictionary<string, string?> Valid() => new()
    {
        ["Payroll:TaxBrackets:0:UpperBound"] = "5000",
        ["Payroll:TaxBrackets:0:Rate"] = "0",
        ["Payroll:TaxBrackets:1:UpperBound"] = "10000",
        ["Payroll:TaxBrackets:1:Rate"] = ".1",
        ["Payroll:TaxBrackets:2:Rate"] = ".2",
        ["Payroll:SocialInsuranceRate"] = ".05",
    };

    [Theory]
    [InlineData("Payroll:SocialInsuranceRate", "-0.01")]
    [InlineData("Payroll:SocialInsuranceRate", "1.01")]
    [InlineData("Payroll:SocialInsuranceRate", null)]
    [InlineData("Payroll:TaxBrackets:0:Rate", "-0.01")]
    [InlineData("Payroll:TaxBrackets:1:Rate", "1.01")]
    [InlineData("Payroll:TaxBrackets:2:Rate", null)]
    [InlineData("Payroll:TaxBrackets:0:UpperBound", "0")]
    [InlineData("Payroll:TaxBrackets:0:UpperBound", "-0.01")]
    [InlineData("Payroll:TaxBrackets:0:UpperBound", "5000.001")]
    [InlineData("Payroll:TaxBrackets:0:UpperBound", "10000000000000000")]
    [InlineData("Payroll:TaxBrackets:0:UpperBound", null)]
    [InlineData("Payroll:TaxBrackets:1:UpperBound", "5000")]
    [InlineData("Payroll:TaxBrackets:1:UpperBound", "4999.99")]
    [InlineData("Payroll:TaxBrackets:2:UpperBound", "15000")]
    [InlineData("Payroll:SocialInsuranceCap", "-0.01")]
    [InlineData("Payroll:SocialInsuranceCap", ".001")]
    [InlineData("Payroll:SocialInsuranceCap", "10000000000000000")]
    public async Task Invalid_bounds_rates_or_cap_fail_startup(string key, string? value)
    {
        var values = Valid(); values[key] = value;
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.Sources.Clear(); builder.Configuration.AddInMemoryCollection(values);
        builder.Services.AddPresentation(builder.Configuration);
        using var host = builder.Build();
        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
    }

    [Fact]
    public async Task Empty_brackets_fail_startup()
    {
        var builder = Host.CreateApplicationBuilder(); builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Payroll:SocialInsuranceRate"] = ".05" });
        builder.Services.AddPresentation(builder.Configuration);
        using var host = builder.Build();
        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    [InlineData("400.00")]
    [InlineData("9999999999999999.99")]
    public async Task Valid_options_start_with_default_null_or_explicit_cap_and_allow_decreasing_rates(string? cap)
    {
        var values = Valid(); values["Payroll:SocialInsuranceCap"] = cap;
        values["Payroll:TaxBrackets:0:Rate"] = ".2"; values["Payroll:TaxBrackets:1:Rate"] = ".1";
        values["Payroll:TaxBrackets:2:Rate"] = "0";
        var builder = Host.CreateApplicationBuilder(); builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(values); builder.Services.AddPresentation(builder.Configuration);
        using var host = builder.Build(); await host.StartAsync();
        var rules = host.Services.GetRequiredService<Domain.Payroll.PayrollRules>();
        Assert.Equal(cap is null ? null : decimal.Parse(cap, System.Globalization.CultureInfo.InvariantCulture), rules.SocialInsuranceCap);
        Assert.Equal(.05m, rules.SocialInsuranceRate);
        Assert.Equal(.2m, rules.TaxBrackets[0].Rate);
        Assert.Null(rules.TaxBrackets[^1].UpperBound);
        await host.StopAsync();
    }

    [Fact]
    public async Task Invalid_payroll_configuration_prevents_host_start()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Payroll:TaxBrackets:0:UpperBound"] = "5000",
            ["Payroll:TaxBrackets:0:Rate"] = "0",
            ["Payroll:SocialInsuranceRate"] = ".05"
        });
        builder.Services.AddPresentation(builder.Configuration);
        using var host = builder.Build();
        var error = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
        Assert.Contains("Payroll", error.Message);
    }
}
