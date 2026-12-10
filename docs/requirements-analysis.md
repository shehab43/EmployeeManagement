# Requirements analysis

Source: [Interface Full-Stack Code Assessment (2026)](Interface_Code_Assessment_2026.pdf), pages 1-5.
Analysis concluded on 2026-12-10; specification subsequently approved and implementation started. BA-006 is revised for the user-approved redesign. The user approved the updated specification and local implementation resumption after the documentation-only review; [implementation progress and impact](domain-redesign-impact.md) are recorded separately.

## Explicit assessment requirements

### Employee management (pages 1-2, Tasks 1-2)

- A backend Web API and a frontend client that communicates with it.
- Employee create, read, update, and delete operations.
- Full name: required, maximum 100 characters.
- Email: required, valid format, unique.
- Job title and department: required.
- Hire date: required and cannot be in the future.
- Base monthly salary: required and greater than zero.
- Status: Active or Inactive.
- Validate on both API and UI; the API remains authoritative.
- Appropriate HTTP status codes, consistent error responses, and global error handling.
- A paginated list endpoint with basic search or filtering.
- UI supports listing, creation, editing, deletion, and clear validation/server errors.

### Payroll (page 2, Task 3)

- Calculate a monthly payslip for a given employee.
- Gross pay = base salary + fixed-amount allowances.
- Income tax uses progressive tax brackets.
- Social insurance = configurable percentage of base salary, with an optional cap.
- Net pay = gross pay - income tax - social insurance - other deductions.
- Tax brackets, insurance rate, and cap are configuration rather than hard-coded rules.
- Expose calculation through the API and display the result in the UI.
- Explicitly handle inactive employees, zero allowances, bracket boundaries, and rounding.
- Document the rounding rule and assumptions; rates need not match any real country's rules.
- The sample payslip URL is an example, not a prescribed API contract.

### Tests, architecture, and delivery (pages 2-5)

- Automated unit tests cover payroll calculations and employee validation, including meaningful edge cases.
- Unit tests run without a real database or network.
- Use a mainstream testing framework; integration/API/frontend component tests are optional.
- Clear layered or modular architecture; business rules independent of frameworks, database, and HTTP.
- Business logic outside controllers and UI components; use dependency injection and abstractions.
- Data access behind an abstraction that can be replaced in tests.
- Safe monetary representation and a defensible explanation.
- OpenAPI/Swagger documentation; a migration or seed approach; seed data or scripts needed to run the app.
- Actual hand-written TypeScript, CSS/SCSS, and chosen backend-language code in the submission.
- External libraries require justification; reused personal code is permitted.
- No committed secrets; provide an environment/configuration example.
- README covers setup/run instructions, architecture and reasons, assumptions, known limitations, and next steps.
- Repository link with meaningful commit history.
- AI usage records include full prompts or chat sessions, AI-generated parts, used skills/custom instructions/tools, and their purposes.
- Assessment asks for roughly 6-8 hours and favors a smaller scope completed well.

### Optional work (pages 2, 4-5)

- Authentication: OIDC SSO or JWT with at least two roles; enforce authorization on the server if included.
- Docker, CI, structured logging, and health checks are bonuses.
- Extensibility for future modules is a quality goal, not a requirement to implement leave or attendance.

## Existing repository facts at the original analysis inspection

Historical baseline below; it predates integrated issue #1 and the partial #2 work.

- Backend: .NET 10, ASP.NET Core, EF Core/SQL Server, Clean Architecture projects, and MediatR pipelines.
- Persistence, repositories, transactions, pagination, centralized soft deletion/auditing, Result handling, and Problem Details infrastructure exist.
- The current business entity is User, with Admin/User roles and authentication support; this is not an Employee model.
- No employee/payroll entities, use cases, or controllers were found in the inspected backend source inventory.
- Frontend: Angular 22, TypeScript, Tailwind/CSS, SSR scaffolding, and an empty client route list.
- Backend tests use a custom executable runner. This differs from the assessment's mainstream-framework requirement and must be resolved before implementation.
- Root and nested AGENTS.md instructions preserve the current stack and architectural boundaries; monetary calculations use decimal in the backend.
- docs/agents configuration specifies GitHub Issues, default triage labels, and single-context domain documentation. This phase explicitly excludes issue creation.
- Working branch at inspection: docs/requirements-analysis; an existing .gitignore modification belongs to the user.

## Analysis conclusion

The user directed conclusion after selecting simple configurable social insurance with the optional cap disabled by default. Payroll input modeling is resolved by BA-006, rounding by BA-007, and the insurance scope by BA-008. The interview is closed; the rejected aggregate-input proposal and withdrawn future-month question are not approved decisions.

Preserve BA-001 through BA-008. The optional cap interpretation below is explicitly labeled as a simple specification default rather than separately approved business policy. Routine implementation details belong in the specification using documented defaults: illustrative configurable rates/brackets, search/filter details, date reference, ordinary email normalization/uniqueness behavior, and a mainstream unit-test framework. Defaults must respect existing approvals and repository instructions; surface any material conflict rather than inventing new payroll rules.

See [specification handoff](specification-handoff.md) for the bounded next phase. No further exhaustive domain interview, implementation, issue creation, commit, or push is part of this phase.

## Scope review following Q5

The assessment is the source of requirements. BA-001 through BA-005 are approved interpretations or assumptions, not additions to the PDF's explicit requirements; all remain in force. BA-006 is an explicit user-approved modeling choice, revised to four entities by [ADR-0003](adr/0003-unified-pay-components-and-departments.md); neither entity count is an explicit assessment requirement. The existing-code inventory above records the pre-implementation inspection, not the current integration state; see [current progress and redesign impact](domain-redesign-impact.md).

| Existing decision | Scope review |
| --- | --- |
| BA-001: Monthly progressive tax on gross | Necessary clarification of a required calculation; retain. |
| BA-002: Current-data calculation without snapshots | Reduces scope; retain the persistence-independent calculation boundary without implementing future snapshot support. |
| BA-003: Inactive/unavailable employees | Directly addresses a required edge case using existing error handling; retain. |
| BA-004: Reject periods before hire month | Adds a small rule not expressly required by the assessment; already approved, so retain without expanding into employment-history workflows. |
| BA-005: Full monthly amounts | Reduces scope; retain without implementing calendars, attendance, proration, or speculative extension mechanisms. |

The unnecessary complexity was primarily in the analysis process: repeated eligibility scenarios, repeated documentation, and detailed discussion of future extensions. The planned test tables below are a scenario reference, not a requirement for a separate test for every repeated row; consolidate overlapping cases into focused tests during specification. Focus on employee validation, payroll formulas, tax thresholds, insurance cap behavior, rounding, zero allowances, and the approved eligibility boundaries.

ADR-0001 overlaps the assumptions record and the assessment's existing business/persistence separation requirement. Retain it and its approved decision; no removal or supersession is authorized. No additional ADR is needed for routine payroll policies or hypothetical future features.

Q6 about future months was not approved and is withdrawn from the interview queue, not converted into a new business decision. Do not introduce a future-payroll workflow, scheduling, forecasts, or an additional date restriction without a required reason. Resolve ordinary requested-month handling in the specification under the existing current-data and eligibility rules.

Stop interviewing when the essential ambiguities above are resolved, summarize any simple defaults, and prepare the specification phase. Do not implement source code, create issues, commit, or push during this session.

## Approved assumptions and decisions

### BA-001: Monthly progressive income tax

Status: approved by the user on 2026-12-10 (Q1).

The assessment explicitly requires progressive tax brackets and configurable thresholds/rates. The following interpretation is an approved business assumption, not an additional explicit assessment requirement:

- Taxable monthly income equals monthly gross pay, including all allowances.
- Apply tax directly to monthly amounts without annualizing.
- Configurable bracket thresholds represent monthly income ranges.
- Apply each bracket's rate only to the portion of gross pay within that bracket, not to the employee's entire gross pay.
- Calculate income tax before subtracting social insurance and other deductions; neither reduces taxable monthly income.

Future verification must cover zero allowances, income exactly at each threshold, income spanning multiple brackets, and deductions that leave the income-tax amount unchanged. Example rates/thresholds and their boundary representation will be captured in the specification; rounding is resolved by BA-007.

Recorded in the README. This is a business calculation assumption; it does not introduce an architectural decision requiring an ADR.

### BA-002: On-demand payslips using current data

Status: approved by the user on 2026-12-10 (Q2).

The assessment requires a monthly payslip calculation but does not require historical snapshots. The following are approved scope assumptions:

- Calculate payslips on demand from current employee data and current payroll configuration.
- Do not persist historical payslip snapshots in the assessment scope.
- The requested month identifies the payroll period; it does not restore historical salaries or configuration values.
- A generated payslip is a calculation result, not a finalized payroll record.
- Keep the calculation engine independent of persistence. Application orchestration supplies the employee inputs and configuration, allowing future snapshot support without rewriting the calculation engine.

Known limitation: recalculating the same payroll period after employee data or configuration changes can produce a different result. Historical reproducibility and finalized payroll records are not supported by this approved scope.

Recorded in the README and [ADR-0001](adr/0001-on-demand-payslip-calculations.md). BA-002 itself does not settle eligibility or proration; see BA-003 through BA-005 for subsequent approvals. Ordinary requested-month handling will be captured in the specification under the scope review above.

### BA-003: Current employee status and availability

Status: approved by the user on 2026-12-10 (Q3).

The assessment explicitly requires handling inactive employees but does not prescribe their eligibility or response. The user approved these rules:

- Reject payslip calculation whenever the employee's current status is Inactive, regardless of the requested payroll month, including months when the employee was Active.
- Return an expected business failure through the existing Result Pattern with error code `Employee.Inactive` and conflict error classification, mapped to HTTP `409 Conflict`.
- Return HTTP `404 Not Found` for nonexistent or soft-deleted employees. A soft-deleted Inactive employee is unavailable and returns 404, not `Employee.Inactive`/409.
- Enforce these rules in the backend even if the UI also prevents the operation.
- Do not produce a payslip result for these failures.

Compatibility checked against existing source: `ProblemDetailsMapper` maps the conflict classification to 409 and the not-found classification to 404, preserving the expected error code in Problem Details. The normal persistence workflow excludes soft-deleted records. No infrastructure change is required by this decision.

Known limitation: current status governs historical-period requests; a currently Inactive employee cannot receive a calculation for a month when they were Active. This is consistent with BA-002's current-data policy. Active status alone does not settle the remaining hire-date or period eligibility rules.

#### Planned BA-003 verification scenarios

These are test requirements, not implemented or executed tests. Isolated eligibility/use-case tests must use test doubles without a real database or network; HTTP mapping can be checked through the existing mapper in isolation.

| Scenario | Expected result |
| --- | --- |
| Existing, non-deleted, currently Inactive employee; current payroll month | Failed Result with `Employee.Inactive`, conflict classification; HTTP 409; no payslip |
| Currently Inactive employee; past month during which they were Active | Same failure; no historical-status override |
| Currently Inactive employee; any other otherwise valid requested month | Same failure regardless of month |
| Nonexistent employee identifier | Not-found failure; HTTP 404; no payslip |
| Soft-deleted employee, whether Active or Inactive | Not-found failure; HTTP 404; no payslip; no deleted-data exposure |
| Direct backend request bypassing any frontend eligibility check | Same backend-enforced failure and HTTP mapping |
| Existing, non-deleted, currently Active employee with otherwise valid inputs | Passes this status/availability gate; calculation may proceed subject to the other approved rules |

Record the exact `Employee.Inactive` code in the API mapping assertion to guard against accidental conversion to an unexpected-server-error response. Soft-delete filtering can additionally be verified by persistence tests when implementing the feature; it must not make core unit tests depend on a real database.

Recorded in the README and glossary. No new ADR is needed: BA-003 applies the approved current-data policy and existing error-handling architecture.

### BA-004: Payroll month must not precede hire month

Status: approved by the user on 2026-12-10 (Q4).

The assessment requires a hire date that is not in the future but does not define eligibility for payroll periods before hiring. The following are approved business assumptions:

- Reject a requested payroll month earlier than the employee's hire month.
- Compare calendar year first and month within that year; do not compare the requested period to the exact hire day or compare month numbers without their years.
- Return an expected business failure using the existing Result Pattern with code `Employee.NotYetHired` and conflict classification, mapped to HTTP `409 Conflict`.
- The hire month itself passes this check, including hires on the last day of that month, subject to other eligibility rules.
- Enforce the rule in the backend, consistent with the assessment's authoritative API validation requirement.
- Do not infer any salary proration policy from BA-004. The amount policy was subsequently approved separately as BA-005.

BA-003 still applies: currently Inactive employees are rejected regardless of payroll month, while unavailable (nonexistent or soft-deleted) employees return 404. Passing the hire-month check does not override those rules or settle whether future payroll periods may be requested.

#### Planned BA-004 boundary verification scenarios

These are test requirements, not implemented or executed tests. Use isolated tests with employee inputs/test doubles and no real database or network; verify the exact business error and HTTP mapping separately as appropriate.

| Scenario | Expected result |
| --- | --- |
| Active employee hired 2026-03-20; request 2026-02 | Failed Result with `Employee.NotYetHired`, conflict classification; HTTP 409; no payslip |
| Active employee hired 2026-03-20; request 2026-03 | Passes hire-month check despite hire day being later than the first day of March |
| Active employee hired 2026-03-01 or 2026-03-31; request 2026-03 | Both pass the same hire-month check; full-month amount assertions belong to BA-005 tests |
| Active employee hired 2026-03-20; request 2026-04, otherwise permitted | Passes hire-month check |
| Active employee hired 2026-01-15; request 2025-12 | Rejected with `Employee.NotYetHired`; verifies previous-year boundary |
| Active employee hired 2025-12-15; request 2026-01, otherwise permitted | Passes hire-month check; verifies next-year boundary |
| Active employee hired 2024-02-29; request 2024-02 | Passes hire-month check; leap-day hire introduces no exact-day restriction |
| Active employee hired 2026-03-20; request 2025-03 | Rejected with `Employee.NotYetHired`; matching month numbers do not override an earlier year |
| Currently Inactive employee; request their hire month | Rejected under BA-003 with `Employee.Inactive`/409 despite passing hire-month check |
| Nonexistent or soft-deleted employee | HTTP 404 under BA-003; no payslip |

Keep these eligibility assertions focused on BA-004; verify full monthly amounts separately under BA-005.

Recorded in the README and glossary. No new ADR is needed: this is a business eligibility rule within the existing architecture.

### BA-005: Full monthly amounts without proration

Status: approved by the user on 2026-12-10 (Q5).

The assessment requires monthly base salary and fixed allowances but does not specify partial-month pay. The following are approved business assumptions:

- Use the full monthly base salary and fixed allowances for every eligible payroll month, including the hire month, regardless of the actual hiring day.
- Do not apply daily proration, working-day calculations, attendance-based adjustments, or partial-month deductions.
- Preserve BA-003 and BA-004: currently Inactive employees are rejected, unavailable employees return 404, and periods earlier than the hire month are rejected.
- This decision does not remove the assessment's ordinary income tax, social insurance, or other deductions. BA-006 subsequently defines the source and validation of fixed employee deduction items; do not invent partial-month deductions.
- Keep the calculation engine extensible for future proration without rewriting its core calculations: keep monetary inputs explicit and separate from tax, insurance, and net-pay calculations. Do not introduce speculative strategies, interfaces, calendars, attendance models, or other abstractions solely for future proration.

Known limitation: an employee hired on the last day of a month receives the same full-month base salary and fixed allowances in the calculation as an otherwise identical employee hired on its first day. This is a documented assessment assumption rather than a jurisdiction-specific payroll policy.

#### Planned BA-005 boundary verification scenarios

These are planned scenarios, not implemented or executed tests. Use isolated tests with valid monetary inputs and configurable payroll rules, without a real database or network. Apply the scope review above when selecting representative cases; no separate future-period policy is a prerequisite for testing full-month amounts.

| Scenario | Expected result |
| --- | --- |
| Otherwise identical Active employees hired 2026-03-01, 2026-03-20, and 2026-03-31; request 2026-03 | Full base monthly salary and full fixed allowances for each; identical gross and resulting deductions/net under identical inputs/configuration |
| Active employee hired 2024-02-29; request 2024-02 | Full monthly amounts despite leap-day hiring; no division by 29 |
| Active employee hired 2025-02-28; request 2025-02 | Full monthly amounts despite last-day hiring in a non-leap February; no division by 28 |
| Active employee hired 2026-04-30; request 2026-04 | Full monthly amounts in a 30-day hire month |
| Hire-month employee with base salary 10,000 and fixed allowances totaling 2,000 | Gross pay 12,000 regardless of hire day; income tax uses full gross under BA-001 and insurance uses full base salary |
| Hire-month employee with zero allowances | Gross equals the full base monthly salary; no artificial allowance or partial-month reduction |
| Same current inputs/configuration in the hire month and a later eligible month | Same full monthly amounts; no attendance or working-day multiplier |
| Currently Inactive employee, including one hired on the last day of the requested month | `Employee.Inactive`/409 under BA-003; no payslip |
| Requested period immediately before the hire month | `Employee.NotYetHired`/409 under BA-004; full-month policy does not bypass eligibility |
| Nonexistent or soft-deleted employee | HTTP 404 under BA-003; no payslip |

Recorded in the README and glossary. No new ADR is needed: this is a business calculation policy with a simple extensibility constraint consistent with ADR-0001, rather than a new architectural mechanism.

### BA-006: Departments and itemized employee pay components

Status: revised and approved explicitly by the user on 2026-12-10. This four-entity design supersedes the previous five-entity choice in ADR-0002; the original itemization requirement remains. BA-001–BA-005 and BA-007–BA-008 are unchanged.

The assessment requires employee department information, fixed allowances, and other deductions but does not prescribe their data model or itemized display. The user approved:

- Business entities: `Employee`, `Department`, `PayComponentType`, and `EmployeePayComponent`. Employee references Department through `DepartmentId`.
- A reusable PayComponentType has a `PayComponentKind` enum value of `Allowance` or `Deduction`. EmployeePayComponent references the employee and type and holds that employee's fixed, non-negative monthly amount; zero is valid and shared type does not imply shared amount.
- Prevent duplicate pay component types for an employee through server-side validation and database uniqueness constraints. Different employees may use the same type with different amounts.
- Seed departments and pay component types and expose only read-only lookups in this scope; no catalog management screens or mutation endpoints.
- Derive gross from base salary plus Allowance-kind amounts, and other deductions from Deduction-kind amounts. Totals are not authoritative stored Employee fields. Display each item individually on the payslip, grouped by kind.
- Income tax and social insurance remain calculated deductions, never assigned employee pay components or counted twice. All allowances still enter taxable gross under BA-001; do not introduce IsTaxable, TaxScheme, PayrollPolicy, or TaxBracket database entities.
- Keep tax brackets, social insurance rate, and optional cap in `appsettings.json`. Bind `PayrollOptions` and `TaxBracketOptions` with the .NET Options Pattern and validate at startup. Application orchestration supplies plain values to the persistence/configuration-provider-independent `PayrollCalculator`.
- Preserve eligibility, full-month amounts, progressive taxation, insurance, monetary transport/precision, and rounding decisions. No historical records, effective dates, percentages on employee items, approval workflows, or speculative abstractions.

#### Focused BA-006 verification scenarios

These are planned tests, not implemented or executed:

- A valid seeded DepartmentId is required; unknown identifiers fail validation and list/detail display the referenced department name.
- Seeded read-only type lookups supply valid kinds. Multiple employee components aggregate and display by their catalog kind; client-supplied labels/kinds cannot redefine catalog values.
- Empty pay component collections contribute zero; zero amounts are accepted and negative/over-precision amounts are rejected.
- Duplicate `(EmployeeId, PayComponentTypeId)` assignments fail; the same type is allowed for different employees with different amounts. Unknown types fail.
- Income tax/social insurance cannot be assigned as fixed items and appear separately, deducted once. Existing tax, insurance, eligibility, and rounding fixtures keep their expected results.
- Invalid options fail startup; a valid final unbounded bracket and a null insurance cap are accepted. Calculator tests use plain supplied rules without configuration providers.
- A forward migration/backfill preserves existing employee/department data; seeding remains idempotent and does not restore deleted employees. No database reset or applied-migration rewrite.

Core calculation and validation tests remain isolated from real databases/networks. Database uniqueness enforcement belongs to persistence verification as needed, without adding a mandatory integration-test project solely for this decision.

Record the superseding schema decision once in [ADR-0003](adr/0003-unified-pay-components-and-departments.md). These revised scenarios are requirements, not claims that executable tests have passed. The user has approved the [impact review](domain-redesign-impact.md), updates to the six existing issues, and local implementation resumption; record test results only when executed.

### BA-007: Monetary precision and rounding

Status: approved explicitly by the user on 2026-12-10.

The assessment requires safe monetary arithmetic and a documented rounding rule. The user approved:

- Use `decimal` for all monetary calculations.
- Validate monetary inputs to a maximum of two decimal places; do not silently round invalid inputs into valid ones.
- Sum all unrounded progressive tax-bracket contributions before rounding total income tax once.
- Round calculated social insurance once.
- Use `Math.Round(amount, 2, MidpointRounding.AwayFromZero)` for these calculated deduction totals.
- Calculate net pay using rounded income tax, rounded social insurance, and itemized monetary inputs. Derive gross and other-deduction totals from those items; all displayed payslip monetary amounts must reconcile exactly.
- Apply consistent scale of two decimal places to database monetary columns. Choose an appropriate consistent total precision in the specification; percentage/rate configuration is not a monetary amount and must retain the precision needed by the calculation.
- Keep implementation straightforward using the standard rounding operation in the calculation engine, without separate rounding services or speculative abstractions.

#### Focused BA-007 verification scenarios

Planned unit tests, not implemented or executed; use decimal fixtures without a real database or network:

- Accept two-decimal monetary inputs such as 1.23 and reject inputs such as 1.234 that exceed the allowed precision.
- Midpoint rounding: calculated tax or insurance of 12.345 becomes 12.35; 12.344 becomes 12.34 and 12.346 becomes 12.35.
- Tax aggregation: bracket contributions of 0.005 and 0.005 produce total tax of 0.01 after aggregation, rather than 0.02 from separately rounding each contribution. These are calculation-test fixtures, not approved production rates/brackets.
- Reconciliation: displayed gross 100.03, income tax 12.35, social insurance 3.34, and itemized deductions 1.11 and 0.22 produce net pay 83.01 exactly.
- Zero calculated deductions remain 0.00 on the payslip; formatting does not introduce additional calculation or rounding differences.

Verify consistent database monetary scale when implementing the schema; this does not require making isolated payroll unit tests depend on a real database.

Recorded in the README and glossary. No ADR is needed for this explicit calculation policy.

### BA-008: Simple configurable social insurance

Status: scope and default-disabled cap explicitly directed by the user on 2026-12-10.

- Calculate social insurance as a configurable percentage of the employee's full base monthly salary, not gross pay.
- Round the calculated deduction once under BA-007.
- Support the optional configurable cap because the assessment mentions it; leave it disabled by default.
- Do not add insurance entities, management screens, additional services, or complex insurance rules.

Simple specification default, selected under the user's instruction to use the simplest reasonable assumptions: represent the optional cap as a nullable maximum monthly deduction. With no configured cap, round `baseSalary * rate`; with a cap, round `Min(baseSalary * rate, cap)`, applying the cap before the single BA-007 rounding step. This is not claimed as an explicit PDF requirement or a separate user approval of the earlier cap-interpretation question. The user asked to conclude rather than continue that discussion.

Focused planned tests: uncapped percentage calculation with default configuration; configured cap below/equal to/above the calculated deduction; zero configured rate; and consistency with BA-007 rounding/reconciliation. Use a small parameterized set without new business scenarios or database/network dependencies. No tests have been implemented or run.

Recorded in the README and glossary. No new ADR is needed.

Create ADRs only for approved decisions with significant reversal cost, a real trade-off, and context a future reader would otherwise miss.

## Session boundary

This phase produces documentation only. Business logic, source changes, GitHub issues, commits, and pushes are excluded by the user's request.
No builds or tests have been executed during this analysis session.
