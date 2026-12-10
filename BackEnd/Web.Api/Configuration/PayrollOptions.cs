using Domain.Entities.Employees;
using Domain.Payroll;
using Microsoft.Extensions.Options;

namespace Web.Api.Configuration;

public sealed class PayrollOptions
{
    public List<TaxBracketOptions> TaxBrackets { get; set; } = [];
    public decimal? SocialInsuranceRate { get; set; }
    public decimal? SocialInsuranceCap { get; set; }

    public PayrollRules ToRules() => new(TaxBrackets.Select(band => new PayrollTaxBand(band.UpperBound, band.Rate!.Value)).ToArray(),
        SocialInsuranceRate!.Value, SocialInsuranceCap);
}

public sealed class TaxBracketOptions
{
    public decimal? UpperBound { get; set; }
    public decimal? Rate { get; set; }
}

public sealed class PayrollOptionsValidator : IValidateOptions<PayrollOptions>
{
    public ValidateOptionsResult Validate(string? name, PayrollOptions options)
    {
        List<string> errors = [];
        if (options.SocialInsuranceRate is not (>= 0m and <= 1m))
            errors.Add("Payroll:SocialInsuranceRate is required and must be between 0 and 1.");
        if (options.SocialInsuranceCap is { } cap && !EmployeeValidation.IsMoney(cap))
            errors.Add("Payroll:SocialInsuranceCap must be non-negative decimal(18,2), or null.");
        if (options.TaxBrackets is not { Count: > 0 })
            errors.Add("Payroll:TaxBrackets must contain bands ending with an unbounded band.");
        else
        {
            var previousBound = 0m;
            for (var index = 0; index < options.TaxBrackets.Count; index++)
            {
                var band = options.TaxBrackets[index];
                var path = $"Payroll:TaxBrackets:{index}";
                if (band is null) { errors.Add($"{path} must contain a band."); continue; }
                if (band.Rate is not (>= 0m and <= 1m)) errors.Add($"{path}:Rate is required and must be between 0 and 1.");
                if (band.UpperBound is { } bound)
                {
                    if (!EmployeeValidation.IsMoney(bound) || bound <= previousBound)
                        errors.Add($"{path}:UpperBound must be positive, strictly increasing decimal(18,2).");
                    previousBound = bound;
                    if (index == options.TaxBrackets.Count - 1) errors.Add($"{path}:UpperBound must be null for final unbounded coverage.");
                }
                else if (index != options.TaxBrackets.Count - 1) errors.Add($"{path}:UpperBound may be null only for the final band.");
            }
        }
        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
