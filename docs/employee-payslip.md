# Monthly payslip (#5)

The feature adds a read-only `GET /employees/{id}/payslip?month=yyyy-MM` and the client-rendered Angular route `/employees/:id/payslip`, linked from each employee in the list. Select a month and choose **Calculate payslip**. Changing the month or employee clears the displayed calculation and cancels any pending request. Monetary values remain the API's exact decimal strings, including on narrow screens.

The requested period must be a strict valid calendar year/month (`0001-01` through `9999-12`). Missing/malformed months return 400 with `Payslip.MonthInvalid` on `month`; malformed identifiers use existing API binding validation. For a syntactically valid request, the backend checks available employee (404 `Employee.NotFound`), current status (409 `Employee.Inactive`), then hire year/month (409 `Employee.NotYetHired`), in that order. The hire month uses full monthly amounts even for a last-day hire. Later periods, including future periods, use current inputs; no current-month restriction is added.

The response includes employeeId, fullName, month, baseMonthlySalary, allowances, deductions, totalAllowances, grossPay, incomeTax, socialInsurance, totalOtherDeductions and netPay. Each item is `{payComponentTypeId, payComponentTypeName, amount}`. Catalog kind determines its group, sorted by type name then identifier. Tax and insurance appear only as separate scalar deductions. Every money field is an invariant string with exactly two decimal places; Domain/Application calculations remain decimal. OpenAPI documents the endpoint, status responses, and monetary strings.

## Configuration

`BackEnd/Web.Api/appsettings.json` includes illustrative monthly rules, with no country-specific statutory guarantee:

```json
"Payroll": {
  "TaxBrackets": [
    { "UpperBound": 5000.00, "Rate": 0.00 },
    { "UpperBound": 10000.00, "Rate": 0.10 },
    { "UpperBound": null, "Rate": 0.20 }
  ],
  "SocialInsuranceRate": 0.05,
  "SocialInsuranceCap": null
}
```

The API binds PayrollOptions/TaxBracketOptions with the .NET Options Pattern and ValidateOnStart. Missing rates, empty bands, invalid rate ranges, non-positive/unordered finite bounds, an early unbounded band, missing final unbounded coverage, and invalid monetary precision/range or negative caps fail startup with Payroll configuration paths. Rates may decrease between bands. A single unbounded band is valid. Null cap disables the maximum deduction; a configured cap limits the raw base-salary insurance deduction before rounding. Restart after configuration changes; ordinary .NET configuration overrides remain supported (for example `Payroll__SocialInsuranceRate`). No database rule entities, migrations, provider service, management UI, or live-reload mechanism are added.

Composition maps validated Options to plain PayrollRules and supplies them to the application query. PayrollCalculator depends only on plain decimal inputs/rules/result. Gross is full base salary plus all allowances. Tax is monthly marginal tax on gross, before all deductions. Raw band contributions are summed before rounding tax once to two places, AwayFromZero. Insurance uses base salary, optional deduction cap, then the same one-time rounding. Net subtracts those rounded values and fixed deductions; it may be negative. No floor or proration is applied.

Reference: base `10000.00`, Transport `1000.00`, Housing `500.00`, Loan repayment `100.00` gives gross `11500.00`, tax `800.00`, insurance `500.00`, net `10100.00`. Cap `400.00` gives insurance `400.00` and net `10200.00`.

## Verification and limits

The xUnit suite tests plain calculator results/boundaries/rounding/caps/reconciliation, fake-repository eligibility and write-pipeline bypass, Options host startup, and period/money contracts. Existing executable regressions are retained and add isolated SQLite/loopback HTTP payslip checks; their hosts explicitly supply valid test payroll configuration. Angular tests exercise the typed HTTP request, itemized values, error/retry states, invalid input/focus, exact large strings and stale-request cancellation. See the [implementation evidence](../ai-usage/implementation-ticket-5.md) for actual executed outcomes.

No payslip is saved, finalized or historical. Repeating a period after employee/rule changes can change its values. This slice performs no SQL Server operation. Full integrated browser, shared SQL, and AXE acceptance belongs to coordinator/#6; unit/HTTP checks do not claim that acceptance. This document and implementation are AI-assisted.
