# Approved domain redesign: implementation impact

Reviewed and approved on 2026-12-10. The user subsequently authorized finalizing/committing documentation separately, updating the six existing issues without changing labels/blockers/numbers, and resuming local implementation with TDD. Verify #1 adaptation before resuming preserved #2 work. No push, PR, merge to develop/main, or issue closure is authorized.

The inspection and pause-state inventory below is the historical redesign-review checkpoint. Its proposed model, contract mappings, acceptance deltas, and adaptation order are now approved. Later progress and actual verification belong in the implementation AI records; statements below about unchanged files/issues describe that completed documentation-only review, not a permanent prohibition on approved implementation.

Current checkpoint: #1's department adaptation is integrated at `7b1b393`; #2's preserved creation/detail/catalog/form implementation is verified on its feature branch and awaiting coordinator integration. See [creation documentation](employee-creation.md) and the [factual AI/test record](../ai-usage/implementation-ticket-2.md). The three applied migrations and original employees are retained. #3–#6 and full integrated acceptance remain outstanding.

## Target and preserved rules

The approved model is Employee -> Department through DepartmentId, plus EmployeePayComponent -> Employee and PayComponentType. PayComponentType.Kind uses the Allowance/Deduction enum; one employee/type pair holds one non-negative fixed monthly amount. Departments/types are seeded and read-only. See revised BA-006 and [ADR-0003](adr/0003-unified-pay-components-and-departments.md), superseding ADR-0002.

Keep tax brackets, insurance rate, and nullable/default-disabled cap in appsettings.json, bound through PayrollOptions/TaxBracketOptions with .NET Options Pattern and startup validation. PayrollCalculator receives ordinary values, without persistence or configuration providers. No IsTaxable, TaxScheme, PayrollPolicy, or TaxBracket database entities.

BA-001–BA-005 and BA-007–BA-008, the financial reference results, API-boundary money strings, existing email/soft-delete/transaction conventions, and native Angular Signals/Services/RxJS remain unchanged. No catalog management, history, proration, optional features, or new architecture.

## Inspected local state

| Checkout / branch | Inspected HEAD | Progress and required preservation |
| --- | --- | --- |
| Original checkout / integration/employee-payroll | 0ced9ed | #1 integrated; clean before this documentation review. Its code still uses free-text Department. Only review documentation is changed now. |
| employee-payroll-1/Interface / codex/feature/employee-payroll-1 | ac44e22 | #1 completed under the prior design; clean worktree, retained. |
| employee-payroll-2/Interface / codex/feature/employee-payroll-2 | 0ced9ed | Uncommitted partial #2 code/tests/migration; retained untouched. Its implementer ended with a usage-limit error and was closed. It is not a completed or verified ticket. |

The feature worktrees are under `C:/Users/Shehab/.codex/worktrees/`; the original checkout is `C:/Users/Shehab/source/repos/Interface`. Pinned develop base remains `297b536d37bc09815e01f51e89bbc4684d9f473e`. No #3–#6 feature branches/worktrees exist. No branch heads moved during this review.

Existing #1 implementation history is retained: `3e33fac` feature, `ac44e22` post-merge verification, integration merge `3ce3c3d`, and integration verification record `0ced9ed`. This review adds no commits.

Prior #1 integrated verification: backend build passed with the existing CS8618 warning; 12/12 xUnit, 45/45 executable regressions, and 5/5 frontend tests passed; frontend production build passed. Local SQL migration/seed, API browse/search/paging/money/error checks, and browser list/search/empty/reset were verified. These are historical results for #1, not redesigned-model acceptance. See the existing per-ticket and merge AI records. No new build or application test was run in this documentation-only review.

## Affected code and reusable work

| Area | Required later adaptation | Preserve/reuse |
| --- | --- | --- |
| Integrated #1 Domain/Employee, EF configuration, seed and migration snapshot | Replace scalar Department with required DepartmentId/reference; add Department and deterministic seeds/backfill in a new migration. | Employee fields/status, decimal storage, CI unfiltered email uniqueness, auditing/filter conventions, existing initial migration. |
| #1 list projection, Web API summary, Angular list model/template/tests | Project departmentId/departmentName and display the referenced name without loading component collections. | Search, paging, lazy/CSR routing, HTTP service, local Signals/RxJS, money formatting, loading/empty/errors, sanitized logging. |
| Partial #2 entities/EmployeeInput/validation/detail/repository/query contracts | Replace AllowanceType, DeductionType, EmployeeAllowance, EmployeeDeduction with PayComponentType/EmployeePayComponent plus enum; use DepartmentId and one collection. | Applicable validation boundaries, Result errors, employee-specific tracked loading, cancellation, transaction orchestration, email behavior. Review before reuse; no completion claim. |
| Partial #2 DbContext/configurations/seed/EmployeeMonthlyItems migration/snapshot | Adapt catalog kinds, required FKs, decimal scale and unique employee/type pair; consolidate old separate tables in the target design. | Existing centralized soft-delete/audit handling and narrow constraint-error translation where valid; keep all current WIP recoverable. |
| Partial #2 create/detail/type controllers and Web API DTOs | Change write/read fields and read-only lookup routes; validate catalog IDs server-side. | Thin controllers, existing error mapping, minimal standard monetary parsing/formatting. |
| Partial #2 unit/regression tests | Replace old separate entity/collection fixtures; add department lookup/reference and shared-kind cases. | Email, invalid input, atomicity, monetary precision, and error behavior assertions that still express approved requirements. |
| Future edit/delete/payslip screens and handlers | Synchronize one tracked collection; soft-delete only employee/assignments; group calculation/display by catalog kind. | Original functional acceptance criteria and existing architecture; no work for these tickets has started. |
| Future payroll configuration | Use PayrollOptions/TaxBracketOptions, .NET binding and startup validation; map to plain calculator rules. | All approved bracket/rate/cap values, formulas, eligibility order, and rounding/reconciliation expectations. |

The partial #2 work includes modified exception/status regression files and a modified GlobalExceptionHandler. These also need review for applicability, without broadening shared error handling. No frontend create form was found in its tracked/untracked source inventory at pause.

## Proposed issue amendments and acceptance deltas

All six live issues were fetched read-only during this review: each is open with `ready-for-agent`. Their bodies still specify the former five-entity constraint. Leave state, labels, dependencies, and bodies unchanged until approved. The deltas below supplement the existing scope/checklists/tests; unaffected criteria remain required. Replace the shared five-entity wording in every issue with revised BA-006/ADR-0003, and retain all other constraints.

| Issue | Local status / dependency | Proposed scope and acceptance delta | Essential verification delta |
| --- | --- | --- | --- |
| [#1 Browse/search](https://github.com/shehab43/EmployeeManagement/issues/1) | Integrated under old model; adaptation has no ticket blocker after authorization. | Add seeded Department and required FK with forward backfill; update list API/UI department fields. Preserve search/paging/money/error behavior. | Upgrade from existing #1 schema without loss; required FK/name projection; idempotent seeds; browse/search/paging/API/UI regressions. |
| [#2 Create employee](https://github.com/shehab43/EmployeeManagement/issues/2) | Partial, uncommitted; blocked on #1 adaptation. | Add the two remaining business entities PayComponentType/EmployeePayComponent and enum, not four separate payroll entities. Read-only department/type lookups; department selector and kind-grouped item editors submit one payComponents collection. Atomic create/detail with server-resolved kinds and valid IDs. | Unknown/missing department/type; correct kind lookup; empty/zero/negative/duplicate components; same type across employees; money/email/atomicity and FK/unique constraints; create/detail/list browser flow. |
| [#3 Edit employee](https://github.com/shehab43/EmployeeManagement/issues/3) | Not started; blocked on #2. | Edit DepartmentId and sync one complete component collection by type. Retain/add/update/soft-delete tracked items atomically; preserve status/email validation and form errors. | Department change reloads correct name; mixed-kind retain/add/update/remove; duplicate/type validation and rollback; unchanged/self-excluded email; edit/reload flow. |
| [#4 Soft delete](https://github.com/shehab43/EmployeeManagement/issues/4) | Not started; blocked on #2, independent of #3. | Existing soft deletion for employee and EmployeePayComponent rows in one transaction; shared Department/PayComponentType rows stay available. No cascade framework. | Employee/components hidden with expected audit behavior; catalogs and other employees unaffected; repeat ->404; email reserved; failure rollback; confirm/list refresh. |
| [#5 Payslip](https://github.com/shehab43/EmployeeManagement/issues/5) | Not started; blocked on #2, independent of #3/#4. | Group current components by seeded kind; retain itemized output and financial/eligibility behavior. Bind appsettings through PayrollOptions/TaxBracketOptions and fail startup on invalid rules. Calculator has no IOptions/configuration/persistence dependency. | Same reference figures, marginal tax/boundaries, midpoint/bracket aggregation, insurance/cap, reconciliation and exact 409/404 codes/order; valid/null-cap and invalid options; no-save behavior; itemized UI/error smoke checks. |
| [#6 Complete verification/docs](https://github.com/shehab43/EmployeeManagement/issues/6) | Not started; blocked on #3/#4/#5. | Verify revised contracts/model/options across complete mandatory flow; update setup/OpenAPI/architecture/AI evidence. Earlier tickets retain feature tests. | Fresh setup plus forward upgrade/backfill and repeat seed; full builds/regressions, CRUD -> payslip -> delete, accessibility, final standards/spec review and remediation. |

Keep the six-ticket graph: `#1 adaptation -> #2 adaptation/completion -> {#3, #4, #5} -> #6`. No implementation is actionable during the pause. After explicit authorization, #1 adaptation is the first unblocked work; #3/#4/#5 may run concurrently after #2 is integrated, subject to isolated worktrees and serialized integration merges. No additional ticket is needed for this redesign.

## Proposed API mapping

The full contract is in [specification section 4](implementation-specification.md#4-api-contract). These are the minimal technical mappings for review:

| Concern | Revised target |
| --- | --- |
| Employee department | Write departmentId; return departmentId/departmentName in list/detail. No free-text department input. |
| Employee monthly inputs | One payComponents array of `{payComponentTypeId, amount}`. Detail adds payComponentTypeName/kind per item. Kind/labels are catalog-owned. |
| Read-only catalogs | GET /departments -> id/name; GET /pay-component-types -> id/name/kind. Replace planned /allowance-types and /deduction-types; no write endpoints. |
| Payslip | Continue allowances/deductions presentation arrays, each derived by kind with payComponentTypeId/payComponentTypeName/amount; financial totals and eligibility failures unchanged. |
| Validation paths | departmentId and payComponents[index].amount/payComponentTypeId; preserve existing Result/Problem Details and minimal monetary strings. |

No compatibility layer is required for the incomplete old-model endpoints. The implemented #1 list contract will change together with its Angular consumer and tests.

## Migration and data preservation

Read-only SQL inspection of local `EmployeePayroll_Acceptance_20261210_1a2604f` found only migration `20261210142413_InitialEmployeeBrowse` applied and tables Employees, Users, and __EFMigrationsHistory. No database writes or reset occurred in this review. The uncommitted #2 migration `20261210144619_EmployeeMonthlyItems` creates old separate catalogs/items and is not applied in that inspected database; do not assume this establishes the state of every database.

On eventual resumption, preserve the applied initial migration and add a forward Department migration/backfill. Seed/map existing department names, including retained records, before enforcing DepartmentId. Cover all retained values; do not silently assign an unrelated department or lose employee data. Distinct legacy names may be inserted during this migration as read-only catalog data; this does not introduce runtime department creation. Keep existing employee IDs, salaries, emails, audit/deletion state, and calculated outcomes.

Before replacing the uncommitted old-component migration, inspect its application state in any environment being used. If applied, migrate existing types/items forward by original kind and retain their amounts/associations; do not reset databases or rewrite applied migrations. No conversion or migration is performed now. Preserve #2 WIP and both feature worktrees for review; do not delete or reset them.

## Review deliverable and limits

Requirements/BA-006, ADR status/new ADR, glossary, specification/API/acceptance/test plans, README, handoff, current-slice notice, and AI session records are updated. Historical user prompts and actual prior verification records retain their original wording/results with supersession pointers where needed.

Repository file inventory (all uncommitted):

- Added: `docs/adr/0003-unified-pay-components-and-departments.md`, `docs/domain-redesign-impact.md`, `ai-usage/domain-redesign-session.md`.
- Modified: `GLOSSARY.md`, `README.md`, `docs/requirements-analysis.md`, `docs/implementation-specification.md`, `docs/specification-handoff.md`, `docs/employee-browsing.md`, `docs/adr/0002-itemized-employee-payroll-inputs.md`, `ai-usage/requirements-analysis-session.md`, `ai-usage/implementation-specification-session.md`, `ai-usage/implementation-session.md`.
- Deleted: none. External coordination notes were marked paused; no feature-worktree files were edited.

Application code, executable tests, migrations, runtime configuration, branch heads, GitHub issues, and databases are unchanged by this review. Revised acceptance criteria are pending implementation and verification. No resumed agent work, new feature branches, commits, pushes, merges, or assessment publication/attachment.
