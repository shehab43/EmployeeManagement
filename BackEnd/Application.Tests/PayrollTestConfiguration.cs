internal static class PayrollTestConfiguration
{
    // Explicit illustrative rules for isolated HTTP hosts, independent of the working directory.
    public static readonly Dictionary<string, string?> Values = new()
    {
        ["Payroll:TaxBrackets:0:UpperBound"] = "5000",
        ["Payroll:TaxBrackets:0:Rate"] = "0",
        ["Payroll:TaxBrackets:1:UpperBound"] = "10000",
        ["Payroll:TaxBrackets:1:Rate"] = ".1",
        ["Payroll:TaxBrackets:2:Rate"] = ".2",
        ["Payroll:SocialInsuranceRate"] = ".05",
    };
}
