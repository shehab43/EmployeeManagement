# Issue #3 — employee editing

Date: 2026-12-11, Africa/Cairo. All changes in this slice are AI-generated/assisted.

## Authority and scope

Assigned checkout: `C:/Users/Shehab/.codex/worktrees/employee-payroll-3/Interface`, branch `codex/feature/employee-payroll-3`, initially clean at `a9a45ae`. First action merged `integration/employee-payroll`, fast-forwarding to `6b89447`. No reset or history rewrite. Integration is reserved for coordinator merger agents.

Read root/backend/frontend AGENTS.md, docs/agents configuration, implementation specification, ADR-0001/0003, GLOSSARY, current #2 code/AI records, and the external assignment/resumed workflow/revised issue/environment pointers. Current explicit authorization supersedes historical pause banners and permits focused local commits and feature merges without another permission question.

Approved seams: public employee update/read use cases and HTTP contract, tracked persistence/transaction regression seam, and rendered Angular form/router with mocked HTTP boundary. Core xUnit tests use fakes/fixed time; relational HTTP regressions use isolated in-memory SQLite and ephemeral loopback hosts. Shared SQL acceptance is coordinator-owned.

Implementation approach: reuse create validation/request mapping/catalogs and the existing form, add a tracked edit command and additive PUT/route/list link, synchronize current items by type through the existing persistence boundary. No migration, catalog writes, payroll calculation, delete feature, or new package.

## Skills and tools

- `tdd`, including tests.md/mocking.md: vertical red/green cycles at already approved public seams.
- `angular-best-practices`, `angular-developer`, including components/HTTP/routes/Signal Forms/testing references: Angular 22 local Signals, shared Signal Form, typed service, lazy client routes and async DOM tests. Nearest frontend AGENTS takes precedence on default OnPush and Service usage.
- Codex functions/running summary, PowerShell/exec sessions, rg/Get-Content: inspection and command orchestration. Initial running-summary calls used an incorrect argument shape and were corrected to two heading labels.
- apply_patch: focused code/test/documentation edits inside the assigned checkout only.
- Git: cleanliness, merge/ancestry/diff and authorized focused local commits. .NET/xUnit/executable runner and npm/Angular/Vitest: actual verification recorded below.

## Exact task prompt

```text
You are the fresh implementer for issue #3. Assigned existing clean worktree C:/Users/Shehab/.codex/worktrees/employee-payroll-3/Interface, branch codex/feature/employee-payroll-3, prepared ata9a45ae. #2 integrated acceptance is PASSED atintegration6b89447. FIRST merge current integration/employee-payroll into your feature (no reset) to receive latest evidence; read C:/Users/Shehab/.codex/worktrees/employee-payroll-context/ticket-3-assignment.md and resumed-workflow.md, issue-3-revised.md, then checkout spec/ADR0003/ADR0001/glossary/all applicable AGENTS/docsagents/TDD and Angular skills. Those pointers are the approved detailed task; follow them in full. Implement employee edit API/UI only. Explicitly check PUT immediately returns the newly selected department name and subsequent GET agrees, in addition to tracked mixed-kind component synchronization and atomic failures. Edit files directly only in your assigned worktree. TDD at already approved public seams; record real red-before-green and actual outcomes, no new permission question. User authorizes local commits and merges into integration but integration itself is RESERVED for coordinator merger agents: do not self-integrate. No push/PR/GitHubwrites/issueclosure/develop-mainmerge/PDF operations/DBreset. No shared SQLDB writes or migration needed for your slice; tests useisolated fakes/SQLite as appropriate. #3/#4/#5 run concurrently, keep sharedAPI/controller/routes/list changes additive and preserve siblings on merging; never touchtheirworktrees. Record exact task+assignment prompt, skills/tools, red/green, tests/results/filemanifest in ai-usage/implementation-ticket-3.md. Run affected backend build+xUnit+regressions and frontendtests/build, preserve existing tests. Before finalhandoff merge latest integration into your feature and rerun affectedchecks; report commits/files/actualchecks andlimitations promptly. Final full browser/SQL/AXE acceptance belongs to coordinator/#6; do not claim it ran ifnot. Read userdatecurrentDec11AfricaCairo forrecords.
```

## Exact assignment pointer text

```text
# Fresh implementer assignment: issue #3 only

Read resumed-workflow.md and issue-3-revised.md here, then your checkout's applicable AGENTS/docsagents, finalized implementation specification, GLOSSARY, ADR-0001/0003, and current #2 implementation/AI record. Latest user authorizes local feature commits and integration merges, not pushing/PRs/develop-main merges/issue closure/PDF operations. Work only in the assigned #3 worktree/branch, confirm integration ancestry without resetting. Use TDD skill/references and applicable Angular skill(s); approved spec/ticket seams require no renewed permission.

Implement edit employee API and Angular screen using the #2 create/detail/catalog work. DepartmentId plus one complete payComponents array; backend resolves seeded types/kind, validates required IDs, amounts/money precision, duplicates, unchanged/self-excluded email and reserved deleted email. Retain/update tracked components by type, add new types, soft-delete omissions, all at existing transaction boundary. Missing/deleted employee -> Employee.NotFound/404. Failed validation/uniqueness must leave all data unchanged and preserve UI inputs; status Active/Inactive changes remain valid. Do not implement delete, calculator, or optional features. Reuse existing form/API and architecture; no new state/serialization/cascade framework.

Functional tests alongside implementation: real public use-case edit/reload, department change, mixed-kind retained/added/updated/omitted components, duplicate/unknown IDs, precision/email conflicts, rollback/no partial persistence, not-found; focused frontend tests of populated form, submit/errors plus existing regressions. Domain/Application unit tests stay isolated from DB/network. Run affected backend build, xUnit/executable regressions, frontend tests/build. No SQL schema change should be needed; if one truly becomes necessary, explain concrete requirement rather than redesigning #2. Do not concurrently migrate shared acceptance DB.

Other implementers concurrently own #4 delete/list behavior and #5 payslip/rules. Worktrees isolate changes; keep shared API/routes edits additive and preserve their methods/routes on later merge. Do not edit another agent's worktree or integration checkout. Record exact assignment/task prompt and actual red/green/build/test evidence plus file manifest in ai-usage/implementation-ticket-3.md. Commit focused files, merge latest integration into feature and rerun affected checks before handoff. Report commits/files/tests/limitations; a fresh merger integrates your feature.
```

## Verification evidence

### Actual red/green cycles

1. Added public HTTP test “PUT changes department immediately and GET reload agrees”; `dotnet run --project BackEnd/Application.Tests/Application.Tests.csproj --verbosity quiet` returned **50/51**, with the new test failing `Expected PUT 200, got 405`. Added update command/validator/tracked loading, shared request-to-input mapping and thin PUT endpoint. Same executable suite returned **51/51**. PUT explicitly maps the selected Department instance instead of the previously loaded navigation; full subsequent GET matches.
2. Added lazy-route/shared form test; `npm test -- --watch=false` returned **10 passed, 1 failed**, with `NG04002` for `employees/employee-one/edit`. Added lazy client edit route, form population and typed service PUT while preserving create behavior. Same suite returned **11/11**. Expanded field-error/retry/not-found/route-change/list checks later passed **14/14**.
3. Added mixed-kind tracked synchronization test: existing suite **51/52**, new test failed `Mixed-kind PUT expected 200, got 500` before synchronization existed. First synchronization implementation still failed **51/52**: removing a required restricted-FK child from the navigation before repository deletion caused EF's severed required relationship error. Temporary test-only diagnostic middleware exposed that exception and was removed. Marking omissions for existing repository deletion **before** removing them from the collection fixed the ordering without a cascade/schema change. Suite then passed **52/52**, including retained row IDs, updated allowance, unchanged deduction, added zero deduction, soft-deleted omission/audit, readding a previously omitted type, empty replacement and unchanged catalog.

Later coverage exercises invalid/duplicate/unknown/deleted references, money precision/range, unchanged/case-insensitive own email, active email conflicts, whole-input atomic failures, both status changes, exact missing/deleted codes, an exception after real SQLite writes with rollback (including hidden item rows), retry, and reserved deleted-email integrity. These reuse established rules; no additional fabricated red cycle is claimed for tests that passed immediately.

### Backend build

`dotnet build BackEnd/EmployeeManagement.sln --no-restore --verbosity minimal`: **PASS**, six projects, 0 warnings/errors on the completed incremental build. A fresh earlier build emitted the pre-existing `AutoMapperExtensions.Mapper` CS8618 warning; it was not fixed by this slice. The first update-handler compile exposed CS8602, fixed by retaining the validated items in a local variable.

An initial xUnit `--no-restore` attempt failed NETSDK1004 because this worktree had no Unit.Tests assets file. Normal solution build restored the existing packages. It then exposed two test-only CS0121 errors from target-typed `new` against FluentValidation overloads; explicit `UpdateEmployeeCommand` resolved them. These setup/compile failures are not behavioral red evidence.

### xUnit

`dotnet test BackEnd/Unit.Tests/Unit.Tests.csproj --no-build --verbosity minimal`: **PASS 42/42**, 0 failed/skipped, fakes/fixed time only; all original 30 retained. No database/network in core unit tests. Existing create test fake gained the new tracked repository method without weakening assertions.

### Executable regressions

`dotnet run --project BackEnd/Application.Tests/Application.Tests.csproj --no-build`: **PASS 54/54**, preserving the original 50 plus four focused HTTP/relational cases. In-memory SQLite and ephemeral loopback hosts only. Host disposal stops all test servers. Expanded rollback item snapshot/status checks also passed before the implementation commit and after integration sync.

The existing production constraint translator deliberately recognizes named SQL Server exceptions. SQLite reserved deleted-email collision therefore returns sanitized 500 in this isolated regression; it proves rejection/whole-update rollback, not SQL Server 409 edit acceptance. Ordinary active-email prechecks do assert exact 409/code/field. Production deleted-email/concurrent mapping is inherited from verified #2 and unchanged; SQL-backed edit response acceptance remains coordinator work. No broad SQLite exception mapping or test-driven production special case was added.

### Frontend tests

`npm ci --no-audit --no-fund`: installed existing locked dependencies; no lockfile/package changes. npm reported blocked install scripts for four dependencies; tests and builds still succeeded without changing script approvals.

`npm test -- --watch=false`: **PASS 14/14**, four files, including all original 10. Public DOM/router + mocked HTTP boundary verifies current values/exact money strings, grouped mixed items, complete PUT body, changed department/status, saved response, input preservation for 400/409/404/500, exact field messages, heading focus, omission, loading failure retry, missing state, route ID reload and fresh list edit link.

### Frontend production build

`npm run build`: **PASS**, 294.09 kB initial browser bundle, 70.29 kB lazy shared create/edit chunk, 0 prerendered static routes.

### Final integration sync and rechecks

Implementation commit: `45cd715` (`feat(employees): edit details and monthly pay components (#3)`). Merged integration `f055e14` into this feature in `4345d1d`; only coordinator evidence arrived and all five checks passed again (backend build with one pre-existing warning, xUnit 42/42, executable 54/54, Angular 14/14, production build).

Integration advanced during those checks to `b36e33e4ae759d1bfb6402582c2c9c73ea26e615`, the coordinator merge of #4 deletion. Merged it into this feature in `ddd9e5fd31552ecb5c343b6acbb4b8e635615c95`. Four additive conflicts were resolved: executable runner keeps both update/delete suites; repository keeps edit graph loading and #4's tracked delete override; controller keeps PUT and DELETE/imports; list keeps Edit link and Delete button. Auto-merged service keeps both methods. #4 code/tests/evidence are inherited, not authored as new #3 functionality. No sibling worktree or integration checkout was edited.

Post-#4 checks at `ddd9e5f` passed: backend build (one pre-existing CS8618 warning), xUnit **44/44**, executable **55/55**, Angular **17/17**, production build (294.09 kB initial, 70.29 kB shared form, 8.79 kB list, zero prerendered routes). Both edit and delete actions/tests remained intact. README status acknowledges integrated deletion; the per-ticket manifest remains the #3 delta and does not attribute sibling files to this implementer.

Merged latest coordinator evidence tip `0477360e2838963880b3a6f95bc96da98cadea7b` in feature merge `25d5d28eeb8bd28ce8629e3c0ea56f638c601475`; only `ai-usage/merge-ticket-4.md` arrived. All five requested checks ran again after this latest sync:

| Final check | Actual outcome |
| --- | --- |
| `dotnet build BackEnd/EmployeeManagement.sln --no-restore --verbosity minimal` | PASS, six projects, 0 errors, 1 pre-existing CS8618 warning in AutoMapperExtensions.Mapper. |
| `dotnet test BackEnd/Unit.Tests/Unit.Tests.csproj --no-build --verbosity minimal` | PASS **44/44**, 0 failed/skipped, including #4's two unit cases. |
| `dotnet run --project BackEnd/Application.Tests/Application.Tests.csproj --no-build` | PASS **55/55**, including both update and delete HTTP/relational cases. |
| `npm test -- --watch=false` | PASS **17/17**, four files, including #4's preserved list-delete tests. |
| `npm run build` | PASS, 294.09 kB initial, 70.29 kB shared create/edit, 8.79 kB list, 0 prerendered routes. |
| `git diff --check` and integration-relative diff check | PASS; no conflict markers or whitespace errors. Git's existing LF/CRLF normalization notices do not indicate test failures. |

Only README/this evidence/editing documentation changed after these checks. Final evidence is committed separately; its SHA is supplied in the handoff. No integration mutation/self-integration occurred. Latest integration is retained as an ancestor; the feature is ready for the coordinator merger.

## Decisions and limitations

No new business decision, production dependency, migration, payroll/deletion feature or catalog write. Exactly the approved four-entity model remains. Domain protects update input invariants before mutation; Application validates referenced catalogs/email, synchronizes tracked entities, and uses the existing single transaction save/rollback boundary. Web API alone maps monetary strings. Angular reuses the existing Signal Form with local state; no new state/serialization/cascade framework.

No shared SQL Server DB writes/migrations/resets, PDF operations, remote/GitHub writes, push/PR/issue closure, develop/main merge, sibling worktree edit, integration-tip mutation or self-integration. Full rendered edit browser/SQL/AXE acceptance belongs to coordinator/#6 and was not run here. User's coordinator update reports #2 rendered create AXE 0 violations/23 passes/0 incomplete, but this is not evidence for the changed shared edit form.

## Exact coordinator steering received during implementation

```text
Coordinator completed rendered #2create browser/AXE checks,0violations23passes0incomplete desktop/mobile; noemployeecreated, alltemporaryassets removed and rootclean, noservers. Latestintegration f055e14 adds ONLY coordinatorAIrecords since6b89447; merge latest beforehandoff. Sharedform #3 and futurepages stillneedfinalintegratedbrowseracceptance. Continue ownscope/tests; no replyneeded untilcompleteunlessblocked.
```

```text
#4 fully integrated and verified, clean integrationHEAD0477360e2838963880b3a6f95bc96da98cadea7b (merge b36e33e code,0477360 evidenceonly). Integratedbuild/32unit/51reg/13front+buildpassed. Merge currenttip beforehandoff, preserveDELETE endpoint/listaction/trackedrepository behavior andtests. No coordinatorservers/DBwrites. Continueassignedscope; no additional interview/scope.
```

## File manifest

Issue #3 delta relative to current integration after preserving #4; no deleted files. Only focused paths were staged for implementation/evidence; sibling changes entered through the feature merge.

```text
A BackEnd/Application.Tests/EmployeeUpdateTests.cs
M BackEnd/Application.Tests/Program.cs
A BackEnd/Application/UseCases/Employees/Commands/UpdateEmployee/UpdateEmployeeCommand.cs
A BackEnd/Application/UseCases/Employees/Commands/UpdateEmployee/UpdateEmployeeCommandHandler.cs
M BackEnd/Domain/Abstractions/Contracts/IEmployeeRepository.cs
M BackEnd/Domain/Entities/Employees/Employee.cs
M BackEnd/Domain/Entities/Employees/EmployeePayComponent.cs
M BackEnd/Infrastructure/Repositorys/EmployeeRepository.cs
M BackEnd/Unit.Tests/CreateEmployeeUseCaseTests.cs
A BackEnd/Unit.Tests/UpdateEmployeeUseCaseTests.cs
M BackEnd/Web.Api/Contracts/Employees/EmployeeWriteRequest.cs
M BackEnd/Web.Api/Controllers/EmployeesController.cs
M FrontEnd/EmployeeManagement/src/app/app.routes.server.ts
M FrontEnd/EmployeeManagement/src/app/app.routes.ts
M FrontEnd/EmployeeManagement/src/app/employees/employee-api.ts
M FrontEnd/EmployeeManagement/src/app/employees/employee-create/employee-create.html
M FrontEnd/EmployeeManagement/src/app/employees/employee-create/employee-create.ts
A FrontEnd/EmployeeManagement/src/app/employees/employee-create/employee-edit.spec.ts
M FrontEnd/EmployeeManagement/src/app/employees/employee-list/employee-list.html
M README.md
A ai-usage/implementation-ticket-3.md
A docs/employee-editing.md
```
