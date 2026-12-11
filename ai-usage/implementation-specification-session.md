# Implementation specification session

Date: 2026-12-10. Assistant: Codex. Scope: documentation only.

Subsequent decision: after implementation began, the user paused it and approved the four-entity redesign; see [the redesign session](domain-redesign-session.md). This record preserves the original specification prompts/approvals; the current specification and ADR-0003 supersede its former five-entity schema.

## Full user prompt for this phase

```text
Prepare the implementation specification using the assessment, requirements analysis, glossary, ADRs, and specification handoff. Preserve BA-001–BA-008, prioritize mandatory scope, and do not implement code, create issues, commit, or push.
```

## Sources and instructions

- Read the assessment's five complete pages using temporary Poppler PNG renders and visual inspection.
- Read root and nested AGENTS.md, docs/agents configuration, requirements analysis, glossary, both existing ADRs, specification handoff, and README.
- Inspected existing repository/pagination/transaction/soft-delete/error mapping and test infrastructure plus Angular configuration to keep the specification compatible with actual code.
- Used the PDF skill already read in this conversation at C:/Users/Shehab/.codex/plugins/cache/openai-primary-runtime/pdf/26.1208.11412/skills/pdf/SKILL.md for complete visual PDF review. No new interview or issue-publication skill was invoked.

## Tools and purpose

- Codex functions/exec_command: read local documentation and source, inspect Git state, render the PDF through bundled pdftoppm, and validate documentation.
- view_image: inspect every assessment page.
- apply_patch: author the specification and this record and add discoverability links to existing documentation.
- Codex app update_running_summary: label the current specification objective.

No GitHub connector, browser, external search, source generator, or new package was used. PDF previews were generated outside the repository in a temporary directory.

## AI-authored deliverables

- docs/implementation-specification.md: requirements/BA traceability, minimum model/constraints, API and UI contracts, formulas/configuration/rounding, explicit implementation defaults, focused verification, and delivery sequence.
- This phase record, and small navigation/status updates to README.md and docs/specification-handoff.md.

BA-001 through BA-008, the glossary, requirements record, and ADRs were preserved. The specification identifies defaults as defaults, including decimal-string transport, database uniqueness, seeded read-only catalogs, illustrative rates/brackets, and optional deduction-cap semantics. No additional business entities, workflows, or ADRs were introduced.

## Verification and limits

Documentation-only checks passed for relative link targets, whitespace, BA-001 through BA-008 traceability, and the four-file documentation-only change scope. Application builds, unit tests, database migration/seed, browser/accessibility checks, and runtime behavior are not executed or claimed by this specification session. No application source, database, issue, commit, or remote branch was changed.

This record preserves the phase prompt and a factual session account; retain the full chat export/share link for assessment submission.

## Provisional approval and review corrections

User response:

```text
The specification is provisionally approved with the following review notes:

- Preserve BA-001–BA-008 and the approved five-entity model.
- Keep monetary string handling minimal and confined to API contracts. Do not introduce financial libraries or unnecessary serialization abstractions.
- Ensure email uniqueness and soft deletion follow the existing repository conventions.
- Reuse the existing transaction and soft-delete infrastructure without introducing a new cascade soft-delete framework.
- Correct the GitHub restriction wording. The prohibition against commits, pushes, and issue creation applies to the current phase only, until explicit approval is provided.
- Do not reopen approved business decisions or expand the scope.

Do not implement code, create issues, commit, or push yet.
```

Read UserConfiguration, UserRepository, UserErrors, and ApplicationDbContext to verify the conventions. Existing email lookups are case-insensitive, the User Email unique index is unfiltered, and normal BaseEntity queries exclude soft-deleted records. Corrected the earlier Employee-specific filtered-email/reuse default to an unfiltered unique Email index and normal filtered prechecks; deleted addresses remain reserved by the database and receive the same non-disclosing conflict response. Removed the proposed NormalizedEmail field in favor of the existing lookup/index pattern. These were implementation defaults, not approved BA decisions; no User source or existing schema was changed.

Clarified API-boundary-only monetary string mapping with decimal internals and no financial/serialization framework. Explicitly reused existing repository deletion, ApplicationDbContext soft-delete/auditing, and transaction handling for the focused employee/item operation, without a cascade framework. Marked approval as provisional and corrected restrictions to apply to the current phase pending explicit future approval. Updated specification, README, and handoff; preserved all BA decisions, the five-entity model, glossary, and ADRs. No code, issues, commits, or pushes were created, and no builds/tests were run.

## Final approval and Angular state-management decision

User response:

```text
Approved. Use native Angular Signals for state management, Angular Services for API communication, and RxJS for asynchronous operations where appropriate.

Keep state local to components unless sharing it through a feature-scoped service is necessary.

Do not introduce NgRx, NgRx Signal Store, or unnecessary state management abstractions.

Document this technical decision briefly in the implementation specification and README.

Finalize the specification without reopening any approved decisions. Do not implement code, create issues, commit, or push yet.
```

Recorded the approved native Signals/component-local state, Angular Services/API, and appropriate RxJS async approach in the specification and README. Shared state may use a feature-scoped service only when necessary; NgRx, NgRx Signal Store, and unnecessary state abstractions are excluded. Marked specification/README/handoff finalized, preserving BA-001 through BA-008, the five-entity model, and current-phase action restrictions. No additional ADR, source implementation, package, test, issue, commit, or push resulted; application builds/tests remain unexecuted in this documentation phase.
