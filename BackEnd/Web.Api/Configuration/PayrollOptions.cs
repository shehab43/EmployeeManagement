using Domain.Payroll;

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
