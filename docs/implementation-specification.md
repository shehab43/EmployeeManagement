# Implementation specification

Prepared and finalized: 2026-12-10. The four-entity redesign, revised contracts, and implementation impact are approved. Implementation is authorized locally using the six existing issues, beginning with adaptation and acceptance verification of #1 before resuming preserved #2 work; see [implementation impact](domain-redesign-impact.md).

## 1. Sources, precedence, and scope

Use the confidential local assessment as the source of mandatory requirements, interpreted by the approved [requirements analysis](requirements-analysis.md), [glossary](../GLOSSARY.md), [ADR-0001](adr/0001-on-demand-payslip-calculations.md), [ADR-0003](adr/0003-unified-pay-components-and-departments.md), and [specification handoff](specification-handoff.md). ADR-0003 supersedes the former five-entity ADR-0002. Follow root/nested AGENTS.md and docs/agents configuration. Never publish, commit, or attach the assessment PDF.

BA-006 is revised to the approved four-entity model; BA-001–BA-005 and BA-007–BA-008 remain unchanged. This document distinguishes assessment requirements, approved assumptions/design, and implementation defaults. The revised API field names/model mappings are approved technical choices, not additional assessment requirements or new payroll policies.

The user explicitly authorized resumption: finalize/commit documentation separately on the existing integration branch, update the six existing issues without changing numbers/labels/blockers, and implement with TDD, fresh implementers, feature worktrees, local commits, and incremental merges into integration. Preserve partial work and databases. Do not push, create PRs, merge into develop/main, or close issues without further approval.

Deliver employee CRUD with API/UI validation, paginated search, an itemized monthly payslip API and UI, configurable tax/insurance, isolated unit tests, and the required run/architecture/AI documentation. Preserve .NET 10, ASP.NET Core, EF Core/SQL Server, MediatR/CQRS, Result/Problem Details, and Angular/TypeScript/CSS. No additional production packages are required by this specification.

Exclude authentication/SSO implementation and other bonuses from the mandatory sequence. Preserve existing authentication support without adding login, role, or Employee/User-linking workflows. No historical payroll, effective dates, finalized records, attendance, proration, percentage allowances, approvals, management screens for payroll rules/types, new architectural patterns, or speculative extension mechanisms.

## 2. Acceptance and decision traceability

| Reference | Acceptance criterion |
| --- | --- |
| Assessment Tasks 1-2 | The Angular client uses the API to list, read, create, edit, and delete employees, including all required fields and clear validation/server errors. |
| Task 2 | The API validates independently, returns consistent Problem Details, and applies pagination plus basic name search. |
| BA-001 / Task 3 | Progressive tax applies to monthly gross including all allowances, without annualizing or subtracting insurance/other deductions from the tax base. Each rate applies only within its band. |
| BA-002 / ADR-0001 | Payslips are on-demand results from current inputs/configuration, never persisted historical or finalized records. Calculation has no persistence/HTTP dependency. |
| BA-003 | Currently Inactive employees fail with `Employee.Inactive`/409 for any period; nonexistent/soft-deleted employees return 404. Enforce on the backend. |
| BA-004 | A period before the hire year/month fails with `Employee.NotYetHired`/409. The hire month passes this check irrespective of hire day. |
| BA-005 | Every eligible month uses full base salary and fixed allowances; no partial-month or attendance adjustment. |
| BA-006 / ADR-0003 | Four business entities: Employee, Department, PayComponentType, EmployeePayComponent. Employee has DepartmentId; types have Allowance/Deduction kind; employee/type pairs are unique with non-negative fixed amounts. Seeded departments/types are read-only. Group and display each payslip item by kind; tax/insurance are calculated separately. |
| BA-007 | Decimal calculations and two-decimal monetary inputs/database scale; sum raw tax contributions then round tax once, round insurance once, use AwayFromZero, and reconcile displayed components exactly. |
| BA-008 / approved configuration design | Insurance is a configurable percentage of base salary; optional cap defaults to null. Tax brackets/rate/cap are in appsettings.json through PayrollOptions/TaxBracketOptions, .NET Options Pattern, and startup validation; no financial configuration database entities or extra insurance service/workflow. |
| Task 4 | Mainstream-framework unit tests cover employee validation and payroll formulas/boundaries without a real database/network. Existing regression tests remain intact. |
| Assessment sections 3-7 | Layer boundaries, OpenAPI, safe configuration, migration/seed instructions, README, hand-written submission code, and transparent AI records are delivered and verified. |

## 3. Data model and validation

Use existing BaseEntity identifiers, centralized auditing, and soft deletion for the four business entities. Existing User is unrelated to Employee and is not part of this business-entity count. Do not expose audit fields or accept client-controlled audit/deletion flags.

| Entity | Minimum business fields and relationships |
| --- | --- |
| Employee | FullName, Email, JobTitle, DepartmentId, HireDate, BaseMonthlySalary, Status; required Department reference and current EmployeePayComponent collection. |
| Department | Name; reusable, seeded and read-only. |
| PayComponentType | Name, Kind; Kind is the PayComponentKind enum with Allowance and Deduction values. Reusable, seeded and read-only. |
| EmployeePayComponent | EmployeeId, PayComponentTypeId, Amount; required employee/type references and fixed monthly amount. |

Required rules: FullName is nonblank and at most 100 characters; Email is nonblank, valid, and unique; JobTitle is nonblank; DepartmentId identifies an available seeded department; HireDate is present and not future; BaseMonthlySalary is positive; Status is Active or Inactive. Component amounts are non-negative; an empty collection and zero amounts are valid. No duplicate PayComponentTypeId within an employee's collection. Kind and labels come from the catalog, never from employee writes.

Implementation defaults:

- Trim surrounding whitespace on human-readable text. Preserve interior spaces and names; do not impose a restrictive name alphabet. Bound Email to 256 characters, matching the existing User email configuration, and JobTitle and catalog Name to 100 characters to define storage limits.
- Follow the inspected email convention: store trimmed Email, use case-insensitive equality as in UserRepository, and enforce an unfiltered unique Email index as in UserConfiguration. Use a case-insensitive comparison/collation consistently for the new Employee lookup and index; no separate NormalizedEmail field or normalization service is required. Normal prechecks exclude the employee being edited and use the existing soft-delete filters. The database still reserves deleted employees' email addresses and rejects reuse with the same email-conflict response; do not bypass filters or expose deleted records to perform that check. This replaces the earlier unapproved filtered-email/reuse default in response to the review note; it changes no BA-001 through BA-008 decision and does not link employees to access accounts.
- Use date-only HireDate and compare to the current UTC calendar date on the server. Obtain today's date outside pure rules and supply it to validation so tests can fix the reference date. Accept an explicit date in `yyyy-MM-dd`; do not convert hire dates through browser timezone timestamps.
- Require Status explicitly, serialize it as `Active` or `Inactive`, and reject unknown values. The UI may initially select Active for new employees.
- Configure all persisted monetary columns as `decimal(18,2)` and validate the representable range as well as decimal precision. Database column limits must produce validation failures rather than overflow or silent rounding. Rates use decimal precision independent of monetary scale.
- Employee create/update includes required DepartmentId and a required payComponents array; an empty array means no items. Each item references an existing, non-deleted seeded PayComponentType and supplies Amount. Missing/null fields or arrays are invalid, not silently substituted during update.
- Preserve category-level name uniqueness as case-insensitive `(Kind, Name)` on PayComponentType; use case-insensitive unique Department Name. Keep the unfiltered unique Employee Email index described above and a filtered unique `(EmployeeId, PayComponentTypeId)` for non-deleted component rows. Keep API duplicate checks and database constraints so concurrent writes cannot bypass integrity.
- Configure required foreign keys without destructive cascade deletion. On employee deletion, the focused use case submits the tracked employee and its current items to existing repository deletion methods; ApplicationDbContext performs the existing centralized soft-delete/audit processing at the existing transaction boundary. Do not introduce a cascade soft-delete framework, recursive graph traversal, new interceptor, or separate persistence coordinator. No restore or type-delete feature is required.

Seed departments and PayComponentTypes, for example Transport/Housing with kind Allowance and Loan repayment/Other deduction with kind Deduction. Both catalogs expose only read operations; income tax/social insurance have no assignable component types. Employee writes cannot create departments/types, change kind, or submit calculated deductions as fixed items. Seed data is illustrative, not a new payroll rule. Do not introduce IsTaxable, TaxScheme, PayrollPolicy, or TaxBracket database entities; a configurable tax band is a calculation input, not an EF entity.

## 4. API contract

Use camelCase JSON, GUID resource identifiers, `yyyy-MM-dd` dates, and strict `yyyy-MM` payroll periods with valid calendar years/months. Use the existing Result and Problem Details conventions; no new response-envelope layer.

### Monetary transport default

Represent money in request/response JSON as invariant decimal strings: for example, `"10000.00"`. Accept at most two fractional decimal places, no grouping/exponent notation, and parse directly to backend decimal without an intermediate double. Return monetary strings with exactly two decimal places. Describe these fields as decimal strings in OpenAPI. Status/paging fields retain their ordinary string/integer/boolean types.

This keeps the supported SQL monetary range safe through JavaScript. Confine string-to-decimal and decimal-to-string handling to Web API request/response DTO mapping using standard parsing/formatting; Domain, Application, and persistence use decimal monetary values. Angular retains the contract strings for input/display and does not recalculate payroll or coerce amounts through JavaScript Number. Do not introduce a financial library, global serialization policy, generic converter framework, or extra monetary service for this contract. This is a technical default preserving BA-007, not a new currency feature.

### Endpoints

| Method and route | Success contract |
| --- | --- |
| GET `/employees?pageNumber=1&pageSize=20&search=...` | 200, existing pagination shape with employee summaries. |
| GET `/employees/{id}` | 200, employee detail including current itemized inputs. |
| POST `/employees` | 201, employee detail and Location pointing to the new resource. |
| PUT `/employees/{id}` | 200, updated employee detail; atomic replacement of editable values/current item sets. |
| DELETE `/employees/{id}` | 204, soft deletion. Subsequent normal reads/deletes return 404. |
| GET `/departments` | 200, available seeded `{id, name}` entries, ordered by name then id; no catalog write endpoints. |
| GET `/pay-component-types` | 200, seeded `{id, name, kind}` entries; kind is `Allowance` or `Deduction`, ordered by kind, name, then id; no catalog write endpoints. |
| GET `/employees/{id}/payslip?month=yyyy-MM` | 200, current-data payslip; no writes or snapshots. |

Employee write fields: `fullName`, `email`, `jobTitle`, `departmentId`, `hireDate`, `baseMonthlySalary`, `status`, and `payComponents`. Each input item is `{payComponentTypeId, amount}`. The client selects catalog identifiers; employee/component row IDs, labels, kinds, payroll totals, audit fields, and calculated deductions are server-owned. The former free-text department and separate write arrays/type lookup routes are replaced by this contract; do not maintain parallel payload models or compatibility abstractions for these uncompleted features.

Detail adds `id`, `departmentName`, and `{payComponentTypeId, payComponentTypeName, kind, amount}` for each current pay component. PUT supplies the complete payComponents array: match retained items by type and update their tracked amounts, add new types, and soft-delete omitted items. It must not physically replace all rows or modify detached entities. A failed command leaves the whole employee/component set unchanged. Order current components by kind, type name, then type id.

List summaries contain the seven assessment fields plus `id`, using `departmentId` and `departmentName` for department information instead of a free-text `department` field, without loading component collections. Reuse `PageinatedList<T>`: `items`, `pageNumber`, `pageCount`, `hasPreviousPage`, `hasNextPage`; do not assume the existing contract exposes total count or page size. Validate pageNumber >= 1, pageSize 1-100, and a paging offset that fits the existing implementation. Missing search means no filter; a trimmed nonblank search performs case-insensitive FullName substring matching. Apply filtering, stable Id ordering, department-name projection, and pagination in the database through existing pagination support.

Payslip fields: `employeeId`, `fullName`, `month`, `baseMonthlySalary`, `allowances` and `deductions` (each `{payComponentTypeId, payComponentTypeName, amount}`), `totalAllowances`, `grossPay`, `incomeTax`, `socialInsurance`, `totalOtherDeductions`, and `netPay`. The two presentation groups are derived from the single current payComponents collection by catalog kind, not separate persisted models. Order each group by type name then type id. Tax/insurance are separate scalar deduction lines, never duplicated in `deductions`. The month labels the calculation; it is not a historical lookup or guarantee of future pay.

### Failures and eligibility order

| Condition | Result / HTTP behavior |
| --- | --- |
| Malformed body/identifier/month, missing fields, invalid amount/precision, duplicate component types, or unavailable referenced department/type | 400, field-level Problem Details with stable error codes. Use paths such as `departmentId` and `payComponents[0].amount`. |
| Employee not found or soft-deleted | Expected `Employee.NotFound` / 404. |
| Currently Inactive employee during payslip request | Expected `Employee.Inactive`, Conflict classification / 409. |
| Period before hire year/month | Expected `Employee.NotYetHired`, Conflict classification / 409. |
| Duplicate employee email, including one reserved by a soft-deleted record or a database uniqueness race | Expected `Employee.EmailNotUnique`, Conflict classification / 409; do not reveal whether the conflicting record is deleted. |
| Recognized employee-item uniqueness race | Expected item-duplicate conflict / 409; no partial persistence. |
| Unexpected failure | Existing sanitized 500 Problem Details; no exception details or employee/payroll values in logs. |

For a syntactically valid payslip request: look up the non-deleted employee, apply current-status eligibility, then hire-month eligibility, then calculate. This preserves 404 for unavailable employees and Inactive failure regardless of period. Existing centralized mapping owns HTTP statuses. Translate known database constraint failures narrowly at the persistence/presentation boundary; do not scatter catch blocks through use cases or map arbitrary database failures as validation errors.

Ordinary period default: a valid requested year/month at or after the hire month is not additionally restricted to the current/past month. This follows the current-data model and adds no forecasting, scheduling, historical status, or additional eligibility workflow.

## 5. Payroll configuration and calculation

Keep the `Payroll` section in `appsettings.json`. Use `PayrollOptions` containing `TaxBracketOptions` entries, SocialInsuranceRate, and nullable SocialInsuranceCap, bound with the .NET Options Pattern and startup validation (`ValidateOnStart`). These are configuration models, not business/database entities. Ordinary deployment configuration overrides may use the existing .NET providers; no custom provider is required. Configuration changes take effect after restart; no management API or live-reload framework.

At composition/application orchestration, supply the validated values as ordinary calculation inputs/rules. `PayrollCalculator` must not receive `IOptions`, `IOptionsMonitor`, `IConfiguration`, EF entities requiring lazy loading, or repositories. Use straightforward mapping; no new provider/factory/policy abstraction is required.

Configuration shape: `TaxBrackets` is an ordered list of `{upperBound, rate}`; `SocialInsuranceRate` is a decimal fraction; `SocialInsuranceCap` is a nullable monetary value, default null (disabled). A band's lower bound is zero for the first band and the preceding upper bound thereafter. The final upper bound is null for an unbounded last band.

Validate configuration before serving requests: brackets are nonempty, finite upper bounds are positive and strictly increasing, only the final band is unbounded, coverage reaches the final unbounded band, and rates are decimal fractions in [0,1]. Bounds/cap obey monetary precision/range and cap is non-negative when present. Invalid configuration must fail startup with a clear configuration error rather than calculate silently with missing rules. Do not impose a tax-rate ordering rule not required by the assessment.

Illustrative defaults, explicitly not country-specific:

| Monthly income portion | Tax rate |
| --- | --- |
| First 5,000.00 | 0% |
| Portion over 5,000.00 through 10,000.00 | 10% |
| Portion over 10,000.00 | 20% |

Use SocialInsuranceRate = 0.05 and SocialInsuranceCap = null in example configuration. Keep these values outside source calculation logic. One common monetary unit is assumed; display two decimal places without implying statutory currency rules or introducing multi-currency support.

Calculation sequence, after approved eligibility checks:

1. Use the full current BaseMonthlySalary and each current EmployeePayComponent amount, including in the hire month. Resolve its kind from PayComponentType before calculation.
2. Sum Allowance-kind amounts; gross = base salary + total allowances. Sum Deduction-kind amounts separately as total other deductions. Include every component exactly once; no IsTaxable flag or type-specific tax scheme.
3. For each tax band, multiply its rate by only the positive portion of gross within that band. At an exact upper boundary, the next band contributes zero. Sum all raw decimal contributions, without rounding individual bands or annualizing.
4. Income tax = `Math.Round(totalRawTax, 2, MidpointRounding.AwayFromZero)`.
5. Raw insurance = base salary multiplied by the configured decimal rate. If cap is non-null, limit the raw deduction to the smaller of it and the cap. Round the resulting insurance once with the same two-decimal AwayFromZero rule.
6. Net = gross - rounded tax - rounded insurance - total other deductions. Render those same components and each input item at two decimals; do not recompute or independently round net from unrounded deductions.

The cap-as-maximum-deduction interpretation remains the simple specification default already documented under BA-008, not an explicit PDF rule or a separately approved cap policy. Do not implement a salary-basis cap or additional cap modes.

Follow the stated net-pay formula exactly; do not add an unrequested floor, rejection rule, or deduction-adjustment workflow.

Reference example with the illustrative configuration: base 10,000.00; allowance lines Transport 1,000.00 and Housing 500.00; other deduction 100.00. Gross is 11,500.00, tax is 800.00, insurance is 500.00, and net is 10,100.00. A configured deduction cap of 400.00 would change insurance to 400.00 and net to 10,200.00; default behavior remains uncapped.

## 6. Implementation placement and reuse

| Layer | Required work |
| --- | --- |
| Domain | Four approved business entities and PayComponentKind enum, controlled invariants, employee/payroll errors, and one straightforward PayrollCalculator with ordinary input/rule/result types. No EF Core, HTTP, options/configuration provider, ambient clock, or persistence calls inside calculations. |
| Application | Feature-organized create/update/delete Commands and list/detail/department-and-type-lookup/payslip Queries; FluentValidation; mapping; current-input loading; eligibility orchestration. Compose through existing repository/transaction/pagination abstractions. |
| Infrastructure | Existing ApplicationDbContext sets/configurations, SQL constraints/indexes, necessary tracked graph loading, migration, and seed. EF-specific async execution and uniqueness-failure recognition stay outside Domain/Application. |
| Web.Api | Thin controllers, binding/OpenAPI, PayrollOptions/TaxBracketOptions binding through .NET Options Pattern with startup validation, and existing Result-to-Problem-Details mapping. |
| Angular | Typed HTTP calls, employee list/form, item editors, month selection, itemized payslip display, and accessible validation/error states. No financial business calculations. |

Reuse the generic repository first. Add only the minimal employee-specific repository operations needed for current detail/payroll input loading and tracked employee/item updates; do not build a new generic query framework. Keep any such interface consistent with existing Domain repository contracts and implementation in Infrastructure. Use projected/no-tracking reads, tracked writes, cancellation tokens, and sequential shared-DbContext operations; avoid N+1 item/type lookups.

Name new write requests with a `Command` suffix and reads with a `Query` suffix to match the inspected pipeline's current behavior. The existing transaction manager/pipeline remains the single save/commit boundary; no handler/repository saves independently, no payslip query opens write transactions, and no UnitOfWork is introduced. This specification does not authorize an unrelated pipeline refactor.

## 7. Minimal frontend behavior

Use existing Angular tooling and styles; follow the nearest frontend AGENTS.md for standalone components, signals, forms, dependency injection, native template control flow, and accessibility.

Approved technical decision: use native Angular Signals for state management, Angular Services with typed HttpClient for API communication, and RxJS for asynchronous operations where appropriate. Keep state local to components; share state through a feature-scoped service only when needed by multiple components. Do not introduce NgRx, NgRx Signal Store, or other unnecessary state-management abstractions. This uses the existing Angular/RxJS stack without a new state or UI package.

Routes: `/employees`, `/employees/new`, `/employees/:id/edit`, and `/employees/:id/payslip`; redirect the root to the employee list. Lazy-load employee routes. Keep data-bearing dynamic employee screens client-rendered within the existing SSR setup rather than prerendering employee records or introducing a new rendering stack.

- List: required employee information, name search, previous/next page controls, create/edit/delete/payslip actions, and loading/empty/failure states. Confirm deletion and refresh the current page; return to a previous page if deleting the last visible item empties it.
- Shared create/edit form: assessment fields including a seeded department selector and allowance/deduction item sections derived from catalog kind. Select seeded component types and enter fixed amounts; prevent duplicate type selection and allow zero values. Submit one complete payComponents array and departmentId, preserve entered values on errors, and show API errors at the corresponding controls plus a concise summary. No department/type creation controls.
- Payslip: explicit month input, request action, all salary/allowance/deduction lines and totals, and a short current-data/non-finalized notice. Default selection may be the current UTC month but requires no month-scheduling feature. Show backend eligibility failures clearly; UI disabling is convenience only.
- Provide visible labels, keyboard operation/focus recovery, accessible error associations/announcements, readable contrast, and layouts usable on narrow screens. Avoid silent failures and stale payslips after changing employee/month.
- Display backend monetary strings exactly; validate textual decimal inputs without calculating salary/tax in components. No download/PDF/printing or type-management screens are required.

## 8. Verification plan

Choose xUnit for the new isolated business/validation suite in a small `BackEnd/Unit.Tests` project referencing Domain/Application. The justified new development dependencies are the mainstream test framework and its test runner/SDK integration. Select compatible versions during implementation; no runtime dependencies are introduced. Preserve `BackEnd/Application.Tests` and its existing executable regression coverage; do not delete/rewrite it solely to standardize frameworks.

| Test group | Focused required assertions |
| --- | --- |
| Employee validation | Required/blank fields; full-name length 100 accepted/101 rejected; email syntax and case-insensitive uniqueness via test double; today accepted/tomorrow rejected with a fixed date; positive salary; valid status; money precision/range; valid DepartmentId required and department name projected correctly. |
| Employee components/catalogs | Empty collection/zero amounts accepted; negatives rejected; duplicate PayComponentTypeId for one employee rejected; same type for different employees allowed; unavailable type rejected; kind comes from the seeded catalog; calculated deductions not assignable. Department/type lookups are read-only and include the required labels/kinds. |
| Payroll formula / BA-001, BA-006 | Reference calculation, multiple item sums, zero allowances/deductions, marginal rather than whole-income taxation; deductions do not reduce taxable gross. Each line and total is represented once. |
| Tax boundaries | At and one monetary cent below/above finite thresholds, and income across multiple bands; sum unrounded bracket contributions before rounding. |
| Insurance / BA-008 | Default null cap percentage of base (not gross), zero rate, and a parameterized below/equal/above configured-cap test. |
| Rounding / BA-007 | Midpoint 12.345 -> 12.35 plus neighboring values; raw bracket contributions 0.005 + 0.005 -> 0.01 total tax; displayed components reconcile to net exactly. |
| Eligibility / BA-003 to BA-005 | Inactive -> exact code/409 regardless of period; unavailable -> 404; previous month/year -> NotYetHired/409; hire-month first/last-day cases both use full amounts. |
| Orchestration / configuration | Read-only payslip performs no save; invalid input cannot partially modify an employee; malformed PayrollOptions/TaxBracketOptions (empty brackets, missing unbounded final band, unordered bounds, invalid rates/cap/precision) fail startup; valid options with null cap succeed. Calculator tests supply plain rules without IOptions/configuration providers. Use fakes, not real database/network services. |

Reuse existing mapper/regression tests for HTTP status/error-code behavior and add targeted assertions where needed. Keep database-specific persistence checks separate from isolated unit tests: verify required department/type foreign keys, the unfiltered email index (including case-insensitive collisions and deleted-address reservation), the filtered employee/component-type unique index, tracked component updates/removals through existing soft deletion, and recognized concurrent uniqueness violations against a dedicated development/test database. Verify forward upgrade/backfill from the existing #1 schema preserves employees and department meanings, and repeated seeding changes no existing/deleted records. Do not reset the current acceptance database. Preserve existing SQLite-based regression checks but do not claim they prove SQL Server-specific index behavior. Optional broader suites are not prerequisites for expanding scope.

Add targeted contract checks for decimal-string parsing/formatting, rejecting over-precision, and preserving a valid amount near the SQL monetary limit without a JavaScript-number conversion. These verify the selected transport default rather than introducing new business rules.

Planned implementation verification commands (not executed in this documentation phase): `dotnet build BackEnd/EmployeeManagement.sln`, `dotnet test BackEnd/Unit.Tests/Unit.Tests.csproj`, and `dotnet run --project BackEnd/Application.Tests/Application.Tests.csproj`; then run `npm ci`, `npm run build`, and the existing frontend test command in `FrontEnd/EmployeeManagement`. Run accessibility checks against implemented employee screens as required by frontend instructions. A browser smoke check covers CRUD, paging/search, item edits, payslip display, and visible validation/eligibility errors. Report actual results and limitations, not just commands.

## 9. Approved incremental delivery sequence

1. Retain integrated #1 work and adapt its department model, seed, list/API/UI projections, and tests. Add a forward migration/backfill after the applied InitialEmployeeBrowse migration; do not rewrite applied history or drop employee data. Seed stable department IDs and map retained free-text department values before enforcing the required FK.
2. Review preserved #2 partial work before adapting it to the shared component model. Do not blindly integrate its old EmployeeMonthlyItems migration/snapshot: first establish whether it has been applied in any environment. The inspected acceptance database has only InitialEmployeeBrowse applied. Keep existing work recoverable and use forward conversion if any old component schema/data has been applied elsewhere. Complete create/detail/catalog API and UI with TDD, existing transactions/uniqueness/soft deletion, and idempotent seeds.
3. Execute #3 edit, #4 soft delete, and #5 payslip as independently testable vertical slices after #2, concurrently only where tooling supports isolation. Include backend/frontend and meaningful tests within each ticket. #5 uses PayrollOptions/TaxBracketOptions and startup validation, pure rules, unchanged financial reference fixtures, and exact monetary display.
4. Integrate incrementally only after authorization; preserve the six-ticket dependency graph and feature worktrees. Introduce no proration/rounding/insurance extension framework or catalog management.
5. Complete #6: verify the complete mandatory flow, migration upgrades and seeds, safe configuration/OpenAPI/setup documentation, accessible UI, actual build/test evidence, and AI records. Conduct the separate final standards/specification reviews and remediation before claiming completion. See the [ticket-by-ticket impact review](domain-redesign-impact.md).

Keep connection strings and signing keys in environment variables/User Secrets or ignored local configuration; include a secret-free example. Existing authentication infrastructure may need development configuration even though new authentication features are excluded. Restrict CORS to the configured frontend origin, retain sanitized exceptions, and avoid logging employee/payroll values. This local assessment scope is not a production payroll deployment.

The submission must satisfy the assessment's hand-written TypeScript, CSS/SCSS, and backend-language requirement while accurately declaring AI-generated/assisted work and including the full prompt/chat export or share link. Do not describe an AI-authored artifact as human-authored. Preserve existing approved documentation rather than duplicating decisions in new ADRs.

## 10. Specification completion

The baseline scope and business decisions remain approved, with BA-006 and its schema replaced by the explicitly approved redesign. Revised API/data mappings, acceptance criteria, and adaptation sequence are finalized and approved. No business interview is reopened. Known limitations remain current-data/non-finalized payslips, no history/proration/statutory rule guarantee, seeded read-only departments/types, and omitted bonuses. Specification defaults remain identified as technical choices rather than explicit PDF requirements.

Definition of done remains satisfaction of mandatory API/UI acceptance criteria and BA-001–BA-008 as revised, valid schema/seed upgrades without data loss, isolated business tests plus relevant persistence/API/frontend checks, successful backend/frontend builds, final review/remediation, and accurate documentation/AI evidence. No optional feature is required. Prior #1 checks prove only the prior slice, not the redesigned system.

The redesign review itself changed documentation only. Implementation now proceeds under explicit authorization; record actual builds/tests/migrations and acceptance results as they occur. Do not discard partial work or reset databases. Publication, pushing, PRs, merging to develop/main, and issue closure remain unauthorized. Revised implementation verification is pending until performed.
