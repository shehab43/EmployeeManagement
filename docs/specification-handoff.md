# Specification handoff

Requirements analysis concluded on 2026-12-10 by user instruction. The next phase is a concise implementation specification, not code implementation or a renewed exhaustive interview.

Specification approved and finalized on 2026-12-10 with review notes and the Angular state-management decision incorporated: [implementation specification](implementation-specification.md). The handoff requirements below are retained as the original scope of that document; no source implementation has been performed.

## Sources and scope

- [Assessment](Interface_Code_Assessment_2026.pdf): source of mandatory requirements.
- [Requirements analysis](requirements-analysis.md): explicit requirements, existing-code facts, approved BA-001 through BA-008, and focused verification scenarios.
- [Glossary](../GLOSSARY.md) and existing ADRs: established vocabulary and approved design context.
- Root/nested AGENTS.md and docs/agents configuration continue to apply.

Prioritize employee CRUD with validation, paginated search/filter, an itemized monthly payslip API and UI, configurable progressive tax and simple social insurance, isolated unit tests, and required submission documentation. Preserve the user-selected five-entity payroll input model and the existing Clean Architecture/CQRS/MediatR stack.

## Specification deliverables

1. Map mandatory requirements and BA-001 through BA-008 to concise acceptance criteria.
2. Define the five entities' minimum fields, relationships, monetary precision, and uniqueness constraints; avoid extra entities or workflows.
3. Define employee CRUD/list, minimal reusable-type lookup, employee item editing, and payslip request/response contracts using the existing error-handling conventions. Reusable types can be seeded; do not infer separate type-management screens from their existence.
4. Describe calculation order and configuration shape: tax on monthly gross, item aggregation, base-salary insurance, default-disabled optional cap, single rounding of tax/insurance, and exact displayed reconciliation.
5. Record simple implementation defaults for remaining details instead of additional interview rounds. Clearly label illustrative rates/brackets and the optional maximum-deduction-cap interpretation; do not imply statutory payroll compliance or separate approval of defaults.
6. Choose a mainstream backend unit-test framework and preserve existing regression coverage. Select representative tests for validation, progressive tax boundaries, item aggregation, insurance, approved eligibility rules, and rounding/reconciliation; consolidate repetitive analysis scenarios.
7. Give a short incremental implementation/verification sequence covering backend, frontend, seed/migration approach, OpenAPI, setup/configuration examples, README, and AI transparency records.

## Boundaries

No historical snapshots, effective dates, finalized payroll workflow, attendance, proration, percentage allowances, approvals, insurance management, speculative abstractions, or separate read/write databases. Authentication and other assessment bonuses are outside the mandatory implementation sequence unless later requested.

Keep financial calculations independent of persistence and HTTP using ordinary explicit inputs; no additional rounding or insurance service is needed. Existing approved decisions remain unchanged.

This handoff is preparation only. Source implementation, GitHub issue creation, commits, and pushes are prohibited in the current documentation/review phase until explicit user approval is provided for the respective action. This phase boundary is not a permanent restriction on future approved work. Builds and tests have not been run because only documentation changed.
