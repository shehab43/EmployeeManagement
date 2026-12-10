# Employee Management and Payroll Calculation

A backend API and Angular client for the Interface Full-Stack Code Assessment (2026).
The implementation specification is approved. Issue #1 implements seeded employee browsing, name search, and pagination through the API and Angular UI. Remaining employee operations and payroll features described below are planned work. See [employee browsing setup and API contract](docs/employee-browsing.md).

## Approved business assumptions

- **BA-001: Monthly progressive income tax.** Taxable income is monthly gross pay, including all allowances, without annualizing. Configurable tax brackets use monthly income thresholds, with each rate applied only to the portion within its bracket. Calculate income tax before subtracting social insurance or other deductions; neither reduces taxable income.
- **BA-002: On-demand payslips.** Calculate payslips using current employee data and current payroll configuration, without persisting historical snapshots. The requested month identifies the payroll period and does not restore historical salaries or configuration values. A payslip is a calculation result, not a finalized payroll record.
- **BA-003: Current employee status determines eligibility.** The backend rejects payslip calculation for a currently Inactive employee for every requested month, using the existing Result Pattern with error code `Employee.Inactive`, mapped to HTTP `409 Conflict`. Soft-deleted or nonexistent employees return HTTP `404 Not Found`; this rule does not depend on frontend checks.
- **BA-004: Payroll periods before hiring.** Reject a payroll month earlier than the employee's hire month using the existing Result Pattern with code `Employee.NotYetHired`, mapped to HTTP `409 Conflict`. Compare calendar year and month, not the exact hire day. The hire month passes this check, subject to the other eligibility rules; this does not define partial-month pay.
- **BA-005: Full monthly amounts without proration.** Use the full monthly base salary and fixed allowances for every eligible payroll month, including the hire month regardless of the hiring day. Do not apply daily proration, working-day calculations, attendance adjustments, or partial-month deductions. BA-003 and BA-004 eligibility rules continue to apply.
- **BA-006: Itemized monthly amounts.** Use reusable `AllowanceType`/`DeductionType` categories and `EmployeeAllowance`/`EmployeeDeduction` items with employee-specific, non-negative fixed monthly amounts. Prevent duplicate types per employee. Aggregate items for gross/net calculation and display each item on the payslip. Income tax and social insurance are calculated separately, never stored as employee deduction items.
- **BA-007: Monetary precision and rounding.** Use `decimal` for monetary calculations and validate inputs to a maximum of two decimal places, with consistent database monetary scale of two. Sum unrounded tax-bracket contributions before rounding total tax once, and round calculated social insurance once, using `Math.Round(amount, 2, MidpointRounding.AwayFromZero)`. Derive net pay from the rounded tax/insurance and itemized monetary inputs so displayed payslip amounts reconcile exactly; no separate rounding service is needed.
- **BA-008: Simple configurable social insurance.** Calculate social insurance as base monthly salary multiplied by a configurable rate, rounded under BA-007. Support an optional cap but leave it disabled by default. No insurance-specific entities, management screens, additional services, or complex rules are required.

For the optional cap, the simple specification default is a maximum monthly deduction, applied before rounding when a cap is configured; an absent/null cap leaves the percentage calculation uncapped. This interpretation is a documented implementation assumption under the scope instruction to use simple defaults, not an explicit assessment rule or a separately approved cap interpretation.

## Architecture decision

The payroll calculation engine will remain independent of persistence. Application orchestration supplies employee inputs and payroll configuration, so future historical snapshot support can be introduced without rewriting the calculation engine. See [ADR-0001](docs/adr/0001-on-demand-payslip-calculations.md).

Keep salary/allowance inputs separate from the core tax, insurance, and net-pay calculation so future proration can adjust those inputs without rewriting the engine. Do not add proration-specific abstractions or a proration implementation for this future possibility.

The itemized model is an explicitly approved choice over two stored aggregate totals; see [ADR-0002](docs/adr/0002-itemized-employee-payroll-inputs.md). It adds no history, effective dates, percentage-based allowances, or approval workflows.

Frontend state uses native Angular Signals, with Angular Services for API communication and RxJS for asynchronous operations where appropriate. Keep state local to components; use a feature-scoped service for shared state only when necessary. Do not introduce NgRx, NgRx Signal Store, or unnecessary state-management abstractions.

## Known limitations

- Historical reproducibility is outside the approved scope: recalculating the same month after employee data or payroll configuration changes can produce a different result.
- Generated payslips are not stored, finalized payroll records.
- An employee who is Inactive today cannot receive a calculation for an earlier month when they were Active; historical employment status is not restored.
- Partial-month employment always uses full monthly base salary and fixed allowances; attendance-based adjustments and partial-month deductions are excluded.
- The assessment uses illustrative configurable financial rules rather than any country's statutory payroll rules. Routine implementation defaults are recorded in the specification, without extending the approved scope.

## Analysis and AI usage

- [Domain glossary](GLOSSARY.md)
- [Requirements analysis](docs/requirements-analysis.md)
- [Specification handoff](docs/specification-handoff.md)
- [Implementation specification](docs/implementation-specification.md)
- [AI-assisted analysis session record](ai-usage/requirements-analysis-session.md)
- [AI-assisted specification session record](ai-usage/implementation-specification-session.md)

This README and the linked analysis documents are AI-assisted. The session record identifies the skills, instructions, and tools used. Setup/run instructions, verification results, and the complete submission documentation will be added as implementation progresses.
