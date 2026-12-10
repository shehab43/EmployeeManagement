# Specification handoff

Requirements analysis concluded on 2026-12-10. After pausing implementation to review the four-entity redesign, the user approved the revised target and authorized local implementation resumption. This handoff is finalized without reopening the business interview.

The [implementation specification](implementation-specification.md) incorporates the approved redesign, existing review constraints, and native Angular Signals decision. [The impact review](domain-redesign-impact.md) records the actual integration/worktree state, affected issue scope, and remaining verification.

## Sources and scope

- [Assessment](Interface_Code_Assessment_2026.pdf): source of mandatory requirements.
- [Requirements analysis](requirements-analysis.md): explicit requirements, existing-code facts, approved BA-001 through BA-008, and focused verification scenarios.
- [Glossary](../GLOSSARY.md) and existing ADRs: established vocabulary and approved design context.
- Root/nested AGENTS.md and docs/agents configuration continue to apply.

Prioritize employee CRUD with validation, paginated search/filter, an itemized monthly payslip API and UI, configurable progressive tax and simple social insurance, isolated unit tests, and required submission documentation. Use Employee, Department, PayComponentType, and EmployeePayComponent, following [ADR-0003](adr/0003-unified-pay-components-and-departments.md), which supersedes ADR-0002. Preserve the existing Clean Architecture/CQRS/MediatR stack.

## Specification deliverables

1. Map mandatory requirements and BA-001 through BA-008 to concise acceptance criteria.
2. Define the four business entities, required Employee.DepartmentId, PayComponentKind enum (Allowance/Deduction), and non-negative fixed EmployeePayComponent amounts unique per employee/type. Keep consistent monetary precision and existing soft deletion/transaction infrastructure; avoid extra entities or workflows.
3. Define employee CRUD/list, read-only seeded department/type lookups, one payComponents write collection, and itemized payslip contracts using existing error handling. Catalogs have no management screens or write endpoints. Resolve labels/kind from the catalog on the backend.
4. Preserve calculation order: tax on monthly gross, aggregation by component kind, base-salary insurance, default-disabled optional cap, single rounding of tax/insurance, and exact displayed reconciliation. Keep configuration in appsettings.json through PayrollOptions/TaxBracketOptions with .NET Options Pattern and startup validation; pass ordinary inputs to PayrollCalculator without configuration-provider/persistence dependencies. No IsTaxable, TaxScheme, PayrollPolicy, or TaxBracket database entities.
5. Record simple implementation defaults for remaining details instead of additional interview rounds. Clearly label illustrative rates/brackets and the optional maximum-deduction-cap interpretation; do not imply statutory payroll compliance or separate approval of defaults.
6. Choose a mainstream backend unit-test framework and preserve existing regression coverage. Select representative tests for validation, progressive tax boundaries, item aggregation, insurance, approved eligibility rules, and rounding/reconciliation; consolidate repetitive analysis scenarios.
7. Give a short incremental implementation/verification sequence covering backend, frontend, seed/migration approach, OpenAPI, setup/configuration examples, README, and AI transparency records.

## Boundaries

No historical snapshots, effective dates, finalized payroll workflow, attendance, proration, percentage allowances, approvals, insurance management, speculative abstractions, or separate read/write databases. Authentication and other assessment bonuses are outside the mandatory implementation sequence unless later requested.

Keep financial calculations independent of persistence and HTTP using ordinary explicit inputs; no additional rounding or insurance service is needed. Only BA-006 and the former schema decision are superseded; BA-001–BA-005 and BA-007–BA-008 remain unchanged. Preserve API-boundary monetary strings, native Angular Signals, Angular Services, and appropriate RxJS; no NgRx.

Current implementation checkpoint: #1's department adaptation is integrated at `7b1b393`; #2's preserved creation/detail/catalog/form work has passed its feature checks and is ready for coordinator integration. The acceptance database retains all three applied migrations and its three original employees. The obsolete, unapplied old-model component migration remains recoverable at preservation commit `020396d`; its active replacement is `20261210181601_EmployeePayComponents`. No applied migration was rewritten or database reset. See the [issue #2 record](../ai-usage/implementation-ticket-2.md). #3–#6 and full integrated API/browser acceptance remain outstanding.

The documentation-only review ran no builds/application tests; prior #1 results do not verify the revised model. Subsequent explicit authorization permits updating the six existing issue bodies (preserving numbers/labels/blockers), a separate documentation commit, TDD implementation in isolated worktrees, local commits, and integration merges. Verify #1 adaptation before resuming preserved #2 work. Do not push, create PRs, merge into develop/main, or close issues until approved. Never publish, commit, or attach the confidential assessment PDF.
