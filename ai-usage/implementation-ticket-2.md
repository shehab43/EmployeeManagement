# Issue #2: preserved employee creation implementation

## Ownership, recovery and preservation

All application code, tests, documentation, and improvements in this ticket are AI-generated/AI-assisted; no human authorship is claimed. The original partial work was interrupted before redesign completion. Planck preserved that WIP at `020396dc0dd97a09f4ce385bf710712954ee4e38`, then merged the department redesign in `925737de600883a84c3fb9d67cdca5a195799afc`, which includes integration `7b1b393d305ee1ce4df5040c6a1edf58d3dd4aff`.

Curie resumed the SAME dirty worktree `C:/Users/Shehab/.codex/worktrees/employee-payroll-2/Interface`, branch `codex/feature/employee-payroll-2`, on 2026-12-10. The coordinator status wait had unexpectedly stalled for about 10,213 seconds; the cause was not established. Planck was closed, and its completed handoff was recovered afterward. It was subsequently consulted only for historical evidence, then closed again. No other implementer was active here. Recovery retained all WIP and did not restart implementation, reset/stash/discard changes, rewrite history, or reset the database.

At continuation start, three migrations were already applied: `20261210142413_InitialEmployeeBrowse`, `20261210174816_EmployeeDepartments`, and `20261210181601_EmployeePayComponents`. Curie did not alter or reapply these migrations. The unapplied old `EmployeeMonthlyItems` source and old separate entities remain recoverable in checkpoint `020396d`; their removal from the active model was already part of Planck's dirty adaptation.

Curie inspected source/tests/diff, current processes, instructions/specification, SQL schema and historical evidence. No task-owned stale API/Angular server was found, and no process was killed. The current source passed the required checks, so Curie's changes were documentation/evidence plus removal of trailing blank lines from the create spec; no new behavioral red/green cycle or application fix is claimed. Local commit and merge-to-feature authorization comes from the explicit recovery assignment. Integration itself remains coordinator-owned.

## Delivered behavior and decisions

- Four business entities: Employee, Department, PayComponentType, EmployeePayComponent; existing Users remains an access identity.
- Read-only department and fixed component catalogs; server resolves available department/type references, catalog names and Allowance/Deduction kind.
- Atomic create and current detail through existing CQRS/MediatR, repositories, Result/Problem Details and transaction pipeline. No handler/repository saves independently.
- One required `payComponents` array; empty/zero accepted, negative/duplicate/unavailable/over-precision/range inputs rejected. Calculated tax/insurance are not fixed components.
- Monetary strings at API boundaries only; decimal internally. Case-insensitive unfiltered email uniqueness reserves deleted addresses; narrow SQL conflict translation retains field paths.
- Forward component migration with deterministic seeded types, decimal(18,2), restricted FKs, active employee/type uniqueness and check constraints. Applied #1 migration/history/data preserved.
- Lazy client-rendered create route, Angular 22 Signal Forms/local Signals/Services/RxJS, grouped editors with one write payload, visible field errors/retry/saved detail, refreshed list. No new package, NgRx, financial framework, update/delete/payslip or optional feature.
- Existing sensitive logging protection retained; SQL constraint diagnostics are redacted from client responses and exception logs.

## Historical evidence attributed to Planck

Sources: external `issue-2-interrupted-handoff.md` and `issue-2-prior-tdd-evidence.md`. These are Planck's retained reports, not Curie executions or independently reproduced historical failures. Coordinator separately reported SELECT verification of original employee retention. Ptolemy's bounded backend static review found no concrete defect; that review excluded frontend and provides no test-execution evidence.

| Behavioral TDD seam | Reported red | Reported green |
| --- | --- | --- |
| HTTP creation/catalog contract, `dotnet run --project BackEnd/Application.Tests/Application.Tests.csproj`, test “HTTP creation, catalogs, validation and current detail use the unified contract” | 49/50; GET /departments returned 404. After endpoint, 49/50 with “Missing exact field path: baseMonthlySalary” for numeric JSON money. | 50/50 after binding-path normalization; later rollback-after-executed-write regression also 50/50. |
| SQL conflict mapping, `dotnet run --project BackEnd/Application.Tests -- --sql-component-acceptance` | “Component conflict lost its field path”. | Probe passed after `Employee.ItemDuplicate` acquired `payComponents`; expanded constraint checks passed with fixtures rolled back. |
| Angular lazy routing, `npm test -- --watch=false`, test “opens the lazy create route and returns to a refreshed list” | 1 failed/8 passed; NG04002 for employees/new. | 9/9 after lazy route wiring. |

Historical compilation failures during contract adaptation, ambiguous validation overload selection, frontend select-event test-helper mistakes, and temporary AXE typing/harness errors are NOT behavioral TDD evidence.

Planck reported xUnit 30/30, executable regressions 50/50, production frontend build, no EF pending model changes, SQL constraints/seed/atomicity/conflict checks and original employee/department checksum retention. Its frontend 11/11 included a temporary AXE test later removed. Curie's retained suite below has 10 tests.

External `issue-2-axe-result.json` and `issue-2-axe-probe.spec.ts` retain jsdom AXE evidence: **0 violations, 16 passes, color-contrast incomplete**. Curie read the result but did not execute that probe. This is NOT a rendered-browser contrast pass or complete WCAG acceptance. No other durable original test logs or full transcript export were handed off; no such artifact is claimed.

## Actual continuation verification (Curie, 2026-12-10)

Commands ran in this feature checkout (frontend commands in `FrontEnd/EmployeeManagement`). These results are independently executed final evidence, separate from the historical reports.

| Check / command | Actual result |
| --- | --- |
| `dotnet build BackEnd/EmployeeManagement.sln --no-restore --verbosity minimal` | PASS; all six projects, 0 warnings, 0 errors. Incremental build; no claim that prior nullable warning was fixed. |
| `dotnet test BackEnd/Unit.Tests/Unit.Tests.csproj --no-build --verbosity minimal` | PASS 30/30, 0 failed/skipped. Core unit tests use fakes/fixed time, no DB/network. |
| `dotnet run --project BackEnd/Application.Tests/Application.Tests.csproj --no-build` | PASS 50/50; existing transaction/persistence/error/list/department regressions plus create/catalog/detail/money contracts, read-only behavior and rollback after an executed write. Relational/HTTP cases use isolated SQLite and an ephemeral loopback HTTP host; these are not the core unit suite. |
| `npm test -- --watch=false` | PASS retained 10/10 in 3 files; no temporary AXE test retained. |
| `npm run build` | PASS production build; initial 293.60 kB, create lazy chunk 69.10 kB; 0 prerendered static routes. |
| EF CLI 10.0.7 `migrations has-pending-model-changes --project BackEnd/Infrastructure --startup-project BackEnd/Web.Api --no-build` | PASS; “No changes have been made to the model since the last migration.” |
| Same EF CLI `migrations list --project BackEnd/Infrastructure --startup-project BackEnd/Web.Api --no-build` | All three expected migrations listed, none pending. |
| `dotnet run --project BackEnd/Application.Tests/Application.Tests.csproj --no-build -- --sql-component-acceptance` | PASS against assigned SQL Server acceptance DB; transactional fixtures rolled back. Exact decimal limit/zero/shared types, untracked detail, duplicate graph atomicity/field mapping, deleted email reservation, FK restriction, amount/kind/calculated-item checks, repeated seed retains changed catalog label/audit. |
| SQLCMD metadata/data SELECTs | Three original stable-ID employees, four types, zero assignments; exactly Departments/Employees/PayComponentTypes/EmployeePayComponents plus Users and migration history. Email collation Latin1_General_100_CI_AS; unfiltered unique email, filtered unique active employee/type, NO_ACTION FKs, enabled/trusted salary/status/amount/type checks. Post-probe counts unchanged. |
| `git merge integration/employee-payroll` | Already up to date; integration tip `7b1b393` already ancestor of `925737d`. No merge conflict or integration-tip mutation. |
| `git diff --check` and final `git diff --cached --check` | PASS finally. Staging first exposed trailing blank lines in the previously untracked create spec; these were removed. Git also emits existing LF-to-CRLF normalization notices. |

EF commands use external `C:/Users/Shehab/.codex/worktrees/employee-payroll-context/tools/dotnet-ef.exe`. SQL connection is the assigned `EmployeePayroll_Acceptance_20261210_1a2604f` on localhost with integrated authentication. No credential is stored; an ephemeral process-only signing value was used for tooling. No database update/reset/drop command ran during this continuation. SQL acceptance is separate from core unit tests and deliberately permits no other database.

After syncing latest integration, final backend build passed with zero warnings/errors, xUnit passed 30/30, executable regressions passed 50/50, retained Angular tests passed 10/10, and production Angular build passed again (293.60 kB initial, 69.10 kB lazy create, zero prerendered static routes). No behavioral source changed; the only test-file edit removed trailing blank lines after the retained suite ran. Staged paths were individually selected/reviewed; no PDF, secret/configuration file, build output or unrelated work was staged. The final feature commit is the commit containing this record; its SHA is supplied in the handoff rather than embedded recursively here.

## Tools, skills and source authority

Read checkout root/backend/frontend AGENTS.md, docs/agents, revised implementation specification, ADR-0001/0003 and glossary. External recovery authority: resumed-workflow.md, issue-2-revised.md, issue-1-redesign-gate.md, environment.md, interrupted handoff and recovered TDD evidence. Superseded workflow/issue snapshots were read only as historical context. Retrieved the original assignment through the coordinator chat's read-only history.

Curie used `tdd` (tests.md/mocking.md), `angular-best-practices`, and `angular-developer`; existing approved seams and explicit recovery scope authorized final verification without reopening approval. Nearest frontend instructions take precedence (Angular 22 default OnPush, Signal Forms, native Signals). Planck additionally reports consulting Signal Forms/testing references and `ui-ux-pro-max` without producing design-system output.

Tools: Codex function orchestration/running summary and read-only chat history, PowerShell, Git, .NET build/xUnit/executable runner, npm/Angular/Vitest, EF CLI, SQLCMD, apply_patch. Purpose: inspect/preserve work, verify behavior/schema and write factual docs. Planck reports PowerShell/Node file operations and externally installed axe-core too. Curie used no browser tool, external website, GitHub mutation, messaging, push, PR, deploy, develop/main merge or self-integration. The confidential assessment PDF was not copied/staged/attached.

## File manifest

The following manifest covers final feature changes relative to integration `7b1b393` (A added, M modified), followed by intentional removals relative to preservation HEAD `925737d`. Removed old-model files were never in the integration baseline; they remain in the checkpoint history. No unrelated files were discarded.

```text
A	BackEnd/Application.Tests/EmployeeCreateTests.cs
M	BackEnd/Application.Tests/ErrorHandlingTests.cs
M	BackEnd/Application.Tests/Program.cs
M	BackEnd/Application/DependencyInjection.cs
A	BackEnd/Application/UseCases/Employees/Commands/CreateEmployee/CreateEmployeeCommand.cs
A	BackEnd/Application/UseCases/Employees/Commands/CreateEmployee/CreateEmployeeCommandHandler.cs
A	BackEnd/Application/UseCases/Employees/EmployeeDetail.cs
A	BackEnd/Application/UseCases/Employees/Queries/GetEmployeeById/GetEmployeeByIdQuery.cs
A	BackEnd/Domain/Abstractions/Contracts/IEmployeeRepository.cs
M	BackEnd/Domain/Entities/Employees/Employee.cs
A	BackEnd/Domain/Entities/Employees/EmployeeErrors.cs
A	BackEnd/Domain/Entities/Employees/EmployeeInput.cs
A	BackEnd/Domain/Entities/Employees/EmployeeValidation.cs
M	BackEnd/Infrastructure/Database/ApplicationDbContext.cs
A	BackEnd/Infrastructure/Database/EmployeeConstraintErrors.cs
M	BackEnd/Infrastructure/Database/EntityTypeConfiguration/EmployeeConfiguration.cs
M	BackEnd/Infrastructure/Database/Migrations/ApplicationDbContextModelSnapshot.cs
M	BackEnd/Infrastructure/DependencyInjection.cs
A	BackEnd/Infrastructure/Repositorys/EmployeeRepository.cs
A	BackEnd/Unit.Tests/CreateEmployeeUseCaseTests.cs
A	BackEnd/Unit.Tests/EmployeeCreationTests.cs
A	BackEnd/Web.Api/Contracts/Employees/EmployeeDetailResponse.cs
A	BackEnd/Web.Api/Contracts/Employees/EmployeeWriteRequest.cs
M	BackEnd/Web.Api/Controllers/EmployeesController.cs
M	BackEnd/Web.Api/DependencyInjection.cs
M	BackEnd/Web.Api/Infrastructure/GlobalExceptionHandler.cs
M	FrontEnd/EmployeeManagement/src/app/app.routes.server.ts
M	FrontEnd/EmployeeManagement/src/app/app.routes.ts
M	FrontEnd/EmployeeManagement/src/app/app.spec.ts
M	FrontEnd/EmployeeManagement/src/app/employees/employee-api.ts
M	FrontEnd/EmployeeManagement/src/app/employees/employee-list/employee-list.css
M	FrontEnd/EmployeeManagement/src/app/employees/employee-list/employee-list.html
M	FrontEnd/EmployeeManagement/src/app/employees/employee-list/employee-list.spec.ts
M	FrontEnd/EmployeeManagement/src/app/employees/employee-list/employee-list.ts
M	README.md
M	docs/domain-redesign-impact.md
M	docs/employee-browsing.md
M	docs/specification-handoff.md
A	BackEnd/Application/UseCases/Departments/Queries/GetDepartments/GetDepartmentsQuery.cs
A	BackEnd/Application/UseCases/Employees/Queries/GetPayComponentTypes/GetPayComponentTypesQuery.cs
A	BackEnd/Domain/Entities/Employees/EmployeePayComponent.cs
A	BackEnd/Domain/Entities/Employees/PayComponentType.cs
A	BackEnd/Infrastructure/Database/EntityTypeConfiguration/EmployeePayComponentConfiguration.cs
A	BackEnd/Infrastructure/Database/EntityTypeConfiguration/PayComponentTypeConfiguration.cs
A	BackEnd/Infrastructure/Database/Migrations/20261210181601_EmployeePayComponents.Designer.cs
A	BackEnd/Infrastructure/Database/Migrations/20261210181601_EmployeePayComponents.cs
A	BackEnd/Web.Api/Controllers/DepartmentsController.cs
A	BackEnd/Web.Api/Controllers/PayComponentTypesController.cs
A	FrontEnd/EmployeeManagement/src/app/employees/employee-create/employee-create.css
A	FrontEnd/EmployeeManagement/src/app/employees/employee-create/employee-create.html
A	FrontEnd/EmployeeManagement/src/app/employees/employee-create/employee-create.spec.ts
A	FrontEnd/EmployeeManagement/src/app/employees/employee-create/employee-create.ts
A	docs/employee-creation.md
A	ai-usage/implementation-ticket-2.md
```

Intentional deletions from preservation HEAD (recoverable at `020396d`):

```text
D	BackEnd/Application/UseCases/Employees/Queries/GetItemTypes/GetItemTypesQuery.cs
D	BackEnd/Domain/Entities/Employees/AllowanceType.cs
D	BackEnd/Domain/Entities/Employees/DeductionType.cs
D	BackEnd/Domain/Entities/Employees/EmployeeAllowance.cs
D	BackEnd/Domain/Entities/Employees/EmployeeDeduction.cs
D	BackEnd/Infrastructure/Database/EntityTypeConfiguration/AllowanceTypeConfiguration.cs
D	BackEnd/Infrastructure/Database/EntityTypeConfiguration/DeductionTypeConfiguration.cs
D	BackEnd/Infrastructure/Database/EntityTypeConfiguration/EmployeeAllowanceConfiguration.cs
D	BackEnd/Infrastructure/Database/EntityTypeConfiguration/EmployeeDeductionConfiguration.cs
D	BackEnd/Infrastructure/Database/Migrations/20261210144619_EmployeeMonthlyItems.Designer.cs
D	BackEnd/Infrastructure/Database/Migrations/20261210144619_EmployeeMonthlyItems.cs
D	BackEnd/Web.Api/Controllers/EmployeeItemTypesController.cs
```

## Remaining limitations and handoff

Full SQL-backed API/browser integrated acceptance and the main external api-acceptance.ps1 have NOT run in this continuation; that script belongs after all features. jsdom AXE color contrast is incomplete. Broader manual keyboard/narrow-screen/contrast checks and final independent standards/spec reviews remain coordinator/#6 work. SQL checksum retention before recovery is attributed to Planck; Curie verified stable IDs/counts/schema and post-probe rollback, not an invented pre-migration checksum baseline.

Feature is ready for coordinator/merger integration; #3/#4/#5 may start only after that integration gate. #6/full-system acceptance remains outstanding. No push, PR, issue changes, develop/main merge or integration mutation was performed.

## Exact original assignment (recovered coordinator prompt)

```text
You are the fresh implementer for issue #2, preserving/adapting the existing partial work. Worktree C:/Users/Shehab/.codex/worktrees/employee-payroll-2/Interface, existing branch codex/feature/employee-payroll-2 currently dirty based on 0ced9ed. FIRST read original checkout C:/Users/Shehab/source/repos/Interface revised spec, ADR-0003/0001, glossary, all applicable AGENTS/docsagents; external context resumed-workflow.md, issue-2-revised.md, issue-1-redesign-gate.md, environment.md. #1 gate now PASSED integrated at bb7cb9d. Do NOT reset/discard/restart WIP. Inspect tracked/untracked diff, locally COMMIT intended existing BackEnd source/tests/migration WIP as an explicitly partial preservation checkpoint (review stage paths, no blind add-A; no PDF/secrets), then merge latest integration into feature and resolve conflicts retaining #1 Department/backfill/projection/test work and applicable #2 validation/create/transaction/error behavior. Rewrite/adapt rather than start over. Old uncommitted EmployeeMonthlyItems migration was NOT applied to named acceptance DB (only InitialEmployeeBrowse and EmployeeDepartments now); inspect any environment you actually use before replacing its active source. Keep original partial migration recoverable in checkpoint commit; remove obsolete four-type schema/classes from active final model and generate new forward component migration after Department migration. Never rewrite applied InitialEmployeeBrowse/EmployeeDepartments or reset DBs. Implement #2 ONLY using TDD and applicable Angular skills: PayComponentType, EmployeePayComponent, PayComponentKind enum Allowance/Deduction; unique active employee/type fixed nonnegative amount with decimal18,2; seeded read-only departments/types catalog GETs; current employee create/detail CQRS/API and Angular create form with department selector, kind-grouped editors but ONE payComponents payload. IDs/kinds/names catalog-owned; valid/nondeleted department/type refs, no calculated tax/insurance assignable, empty/zero accepted, duplicates/negative/precision/moneyrange/email cases rejected, email remains reserved even if deleted, atomic transaction via existing pipeline, Result/ProblemDetails exactfieldpaths; API moneystring mapping minimal. Preserve BA001–8 except revisedBA006, no history/optional features/state packages. Existing #1 nativeSignals/Service/RxJS/paging search to remain. Add focused isolated unit tests and persistence/API/frontend tests alongside; actual red-before-green evidence, backend build+xUnit+regressions, frontend tests/build, EF pending-model/migration consistency. You may serially apply the new forward component migration to existing named isolated acceptance DB and verify idempotent seeds/constraints without resetting or altering other databases; main owns later full API/browser gate. No update/delete/payslip implementation yet (future tickets). Local commits authorized; no push/PR/issue changes/develop-main merges/PDF. Record exact prompt, preserved checkpointSHA, adaptation/TDD/results/file manifest in ai-usage/implementation-ticket-2.md; update relevant current docs succinctly. Before final handoff merge latest integration into feature and rerun affected checks. Report actual commits/files/tests/limitations; do not self-merge into integration.
```

## Exact recovery assignment

```text
Recovery continuation of issue #2 in EXISTING dirty worktree C:/Users/Shehab/.codex/worktrees/employee-payroll-2/Interface, branch codex/feature/employee-payroll-2. Prior implementer Planck was closed after a coordinator wait unexpectedly stalled for hours and it did not return a requested checkpoint. All WIP is preserved. DO NOT restart/rewrite from scratch/reset/discard. Read external resumed-workflow.md, issue-2-revised.md, issue-1-redesign-gate.md, original assigned #2 prompt in coordinator chat context if available (otherwise current spec is authority), environment.md and checkout AGENTS/docsagents/spec/ADR0001/0003/glossary/TDD/Angular skill. Original WIP checkpoint020396d and integration merge925737d preserve old schema/implementation; branch includes integration7b1b393. Current large dirty diff adapts entities/backend/DTOs/tests and Angular create form. Current acceptance database has all THREE migrations applied: InitialEmployeeBrowse, EmployeeDepartments, EmployeePayComponents20261210181601; exactly four business tables Dept/Employees/PayComponentTypes/EmployeePayComponents plus existingUsers. Original3employees retained. Never rewrite these applied migrations or reset DB. Retain actual current work and finish remaining #2 acceptance. FIRST inspect existing source/tests, current commands/processes; stop only your task-owned stale servers if any, do not kill unrelated processes. Run actual targeted baseline tests/builds promptly to identify remaining failures, fix through meaningful TDD loops. Existing old-agent red/green/test results were not durably handed off; do NOT fabricate/claim them. Record only tests you actually execute and their outcomes, preserving the fact prior work was AI-authored and interrupted. Finish backend create/detail/read-only departments and component catalog + Angular create route/form, server-resolved kind/department/non-negative unique type fixed amounts, API-boundary moneystrings, database CI email reservation/atomic existingtransactions. No update/delete/payslip or optional features. Core unit tests no DB/network, reuse existing architecture/nativeSignals/Services/RxJS noNgRx. Actual backend build/xUnit/executable regressions, frontend tests/build, EFpending model/migrations and relevant SQLseed/constraints. A bounded staticbackend reviewer found no concrete defects previously; not proof tests passed. Write complete factual ai-usage/implementation-ticket-2.md including preservation checkpoints, continuation reason and actual results/filemanifest; update current docs succinctly. Commit focused intended files (no PDF/secrets), merge latestintegration beforehandoff and rerunaffectedchecks. No push/PR/GitHubchanges/develop-mainmerge/self-integration. Report verified feature commit promptly; coordinator merger integrates then unblocks #3/4/5. Main full API acceptance script remains unexecuted and belongs afterallfeatures. No other implementer is active in this worktree.
```

Follow-up steering: read the recovered completed handoff immediately; core implementation was done, retained frontend suite and final backend build required own reruns. Attribute Planck's results and jsdom AXE limitations. Then read recovered historical behavioral TDD evidence, include it as attributed history, and do not treat compile/helper/harness failures as behavioral red-green. These instructions were followed. This document records task prompts and evidence; it is not an exported full conversation.
