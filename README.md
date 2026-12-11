# Employee Management and Payroll Calculation

A backend API and Angular client for the Interface Full-Stack Code Assessment (2026).
The employee list, creation, current detail, read-only catalogs, atomic editing, soft deletion, and itemized monthly payslips are integrated. Start with [setup and demo](docs/setup.md), [architecture and dependencies](docs/architecture.md), and [verification and submission limitations](docs/submission-verification.md). Feature contracts: [browsing](docs/employee-browsing.md), [creation](docs/employee-creation.md), [editing](docs/employee-editing.md), [deletion](docs/employee-soft-delete.md), and [payslips/configuration](docs/employee-payslip.md).

## Approved business assumptions

- **BA-001: Monthly progressive income tax.** Taxable income is monthly gross pay, including all allowances, without annualizing. Configurable tax brackets use monthly income thresholds, with each rate applied only to the portion within its bracket. Calculate income tax before subtracting social insurance or other deductions; neither reduces taxable income.
- **BA-002: On-demand payslips.** Calculate payslips using current employee data and current payroll configuration, without persisting historical snapshots. The requested month identifies the payroll period and does not restore historical salaries or configuration values. A payslip is a calculation result, not a finalized payroll record.
- **BA-003: Current employee status determines eligibility.** The backend rejects payslip calculation for a currently Inactive employee for every requested month, using the existing Result Pattern with error code `Employee.Inactive`, mapped to HTTP `409 Conflict`. Soft-deleted or nonexistent employees return HTTP `404 Not Found`; this rule does not depend on frontend checks.
- **BA-004: Payroll periods before hiring.** Reject a payroll month earlier than the employee's hire month using the existing Result Pattern with code `Employee.NotYetHired`, mapped to HTTP `409 Conflict`. Compare calendar year and month, not the exact hire day. The hire month passes this check, subject to the other eligibility rules; this does not define partial-month pay.
- **BA-005: Full monthly amounts without proration.** Use the full monthly base salary and fixed allowances for every eligible payroll month, including the hire month regardless of the hiring day. Do not apply daily proration, working-day calculations, attendance adjustments, or partial-month deductions. BA-003 and BA-004 eligibility rules continue to apply.
- **BA-006: Departments and itemized monthly amounts (revised).** Use four business entities: `Employee`, `Department`, `PayComponentType`, and `EmployeePayComponent`. Employee references `DepartmentId`. Reusable pay component types have a `PayComponentKind` of `Allowance` or `Deduction`; each employee/type association holds a non-negative fixed monthly amount and cannot be duplicated. Departments and types are seeded and read-only. Aggregate by kind and show every item on the payslip; income tax and insurance remain separate calculated deductions.
- **BA-007: Monetary precision and rounding.** Use `decimal` for monetary calculations and validate inputs to a maximum of two decimal places, with consistent database monetary scale of two. Sum unrounded tax-bracket contributions before rounding total tax once, and round calculated social insurance once, using `Math.Round(amount, 2, MidpointRounding.AwayFromZero)`. Derive net pay from the rounded tax/insurance and itemized monetary inputs so displayed payslip amounts reconcile exactly; no separate rounding service is needed.
- **BA-008: Simple configurable social insurance.** Calculate social insurance as base monthly salary multiplied by a configurable rate, rounded under BA-007. Support an optional cap but leave it disabled by default. No insurance-specific entities, management screens, additional services, or complex rules are required.

For the optional cap, the simple specification default is a maximum monthly deduction, applied before rounding when a cap is configured; an absent/null cap leaves the percentage calculation uncapped. This interpretation is a documented implementation assumption under the scope instruction to use simple defaults, not an explicit assessment rule or a separately approved cap interpretation.

## Architecture decision

The payroll calculation engine is independent of persistence. Application orchestration supplies employee inputs and payroll configuration. See [ADR-0001](docs/adr/0001-on-demand-payslip-calculations.md).

Keep salary/allowance inputs separate from the core tax, insurance, and net-pay calculation so future proration can adjust those inputs without rewriting the engine. Do not add proration-specific abstractions or a proration implementation for this future possibility.

The four-entity model supersedes the former five-entity design while retaining itemization; see [ADR-0003](docs/adr/0003-unified-pay-components-and-departments.md). It adds no history, effective dates, percentage-based allowances, or approval workflows. All other approved business assumptions remain unchanged.

Tax brackets, social insurance rate, and the default-disabled optional cap are in `appsettings.json`, bound through `PayrollOptions` and `TaxBracketOptions` using the .NET Options Pattern and startup validation. Composition supplies ordinary rule values to `PayrollCalculator`, which has no EF Core, `IConfiguration`, or `IOptions` dependency. No `IsTaxable`, `TaxScheme`, `PayrollPolicy`, or `TaxBracket` database entities are introduced.

Frontend state uses native Angular Signals, with Angular Services for API communication and RxJS for asynchronous operations where appropriate. Keep state local to components; use a feature-scoped service for shared state only when necessary. Do not introduce NgRx, NgRx Signal Store, or unnecessary state-management abstractions.

## JWT authentication bonus: Development setup

The implementation follows [AUTH-001–AUTH-007](docs/auth-requirements-analysis.md). Employee is the sole login identity. All employee, catalog, and payroll endpoints require a JWT. HR can use all of them; an Employee can read only their own payslip. Public `POST /auth/login` returns `accessToken`, UTC `expiresAt`, `employeeId`, and `role`.

Apply the forward EF migration before starting the API. For a fresh Development database, enable the existing sample seed and then the authentication seed with `Seed__Employees=true` and `Seed__Auth=true`. Supply `Seed__OmarPassword`, `Seed__AlicePassword`, and `Jwt__SecretKey` through environment variables or .NET User Secrets. The signing key must be at least 32 UTF-8 bytes. `Jwt__Issuer`, `Jwt__Audience`, and `Jwt__ExpirationMinutes` are configurable; the lifetime defaults to 30 minutes. Startup rejects invalid JWT settings, and enabled auth seeding rejects missing passwords or conflicting sample state. Never commit or log secrets.

The seed uses the existing hasher, creates no extra employees, and preserves credentials and roles on reruns. Existing and newly created employees default to Employee with no credentials. Omar receives HR only when his credentials are first provisioned; Alice remains Employee. There is no registration or credential-management API. Angular keeps tokens only in memory: reload, expiration, or logout requires another login. Logout does not revoke a JWT held elsewhere before expiration. The backend checks current employee status and role on protected requests.

## Known limitations

- Historical reproducibility is outside the approved scope: recalculating the same month after employee data or payroll configuration changes can produce a different result.
- Generated payslips are not stored, finalized payroll records.
- An employee who is Inactive today cannot receive a calculation for an earlier month when they were Active; historical employment status is not restored.
- Partial-month employment always uses full monthly base salary and fixed allowances; attendance-based adjustments and partial-month deductions are excluded.
- The assessment uses illustrative configurable financial rules rather than any country's statutory payroll rules. Routine implementation defaults are recorded in the specification, without extending the approved scope.
- Production deployment, credential management, and token revocation are outside this assessment delivery.
- The template emits an AutoMapper development/testing license warning. No production license is asserted here.

## Analysis and AI usage

- [Domain glossary](GLOSSARY.md)
- [Requirements analysis](docs/requirements-analysis.md)
- [Specification handoff](docs/specification-handoff.md)
- [Implementation specification](docs/implementation-specification.md)
- [Approved redesign and implementation impact](docs/domain-redesign-impact.md)
- [AI-assisted redesign session record](ai-usage/domain-redesign-session.md)
- [AI-assisted analysis session record](ai-usage/requirements-analysis-session.md)
- [AI-assisted specification session record](ai-usage/implementation-specification-session.md)

Code and documentation include AI-authored and AI-assisted work. Per-ticket implementation and merge records in [ai-usage/](ai-usage/) identify prompts, tools, changes, and actual checks; [issue #6](ai-usage/implementation-ticket-6.md) records submission readiness and the [coordinator acceptance record](ai-usage/integrated-acceptance.md) documents the actual API/browser/AXE results. The [independent final review](ai-usage/final-code-review.md) and remediation are complete. These records are not a full chat export. No human handwritten-code authorship is claimed; the submitter must resolve any assessment authorship/export obligation before submission. The confidential assessment PDF is excluded.
