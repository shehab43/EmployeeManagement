# Integrated SQL/API/browser acceptance

Date: 2026-12-11 (Africa/Cairo). Coordinator: Codex. Functional source: integration/employee-payroll at `af9f8c1`. Actual acceptance below is distinct from the pending final independent code review and is not a full chat export.

## Tools and boundaries

Used approved specification/BA-001–BA-008 (revised BA-006)/ADR-0001/0003, PowerShell HTTP probes, SQLCMD with integrated authentication, the external coordinator API harness, and the computer-use skill/cua_repl. Externally installed axe-core ran through a temporary local script/key-event hook; browser evaluation read DOM results/geometry only. No runtime library added. JWT key was random/process-only, never printed/persisted. No PDF copied, committed, published, or attached. All work remained local.

## Actual SQL-backed API flow

External `api-acceptance.ps1` completed exit0 against `EmployeePayroll_Acceptance_20261210_1a2604f`, asserting public HTTP statuses, exact codes, monetary strings, and independently worked figures:

- Catalogs200; create201/detail200/search discovery; duplicate email409; unknown department, excess precision, duplicate types, invalid pagination and malformed month400.
- Hire-month full amounts: base10000, Transport1000, Housing500, fixed deduction100 -> gross11500.00, tax800.00, insurance500.00, other100.00, net10100.00. Displayed components reconcile.
- Prehire409/Employee.NotYetHired; invalid PUT400 leaves current inputs/items unchanged; immediate changed department agrees with GET.
- CurrentInactive409/Employee.Inactive takes precedence over prehire. Same-month current-data recalculation with base11000 ->12500.00 gross,1000.00 tax,550.00 insurance,100.00 other,10850.00 net.
- Empty components ->10000.00/500.00/500.00/0.00/9000.00. Omitted types can be re-added without physically replacing retained rows.
- Delete204; subsequent detail/payslip/repeated delete404/Employee.NotFound; deleted email reserved409/Employee.EmailNotUnique; normal list excludes deleted record; catalogs unchanged.

First run passed the reference calculation then hit PowerShell's parser restriction on a valid general-error JSON key with an empty name. Corrected only the harness with `ConvertFrom-Json -AsHashtable`, soft-deleted its known synthetic fixture, and reran successfully. Earlier read-only gate corrected an array-wrapper mistake without application changes. These are harness failures, not reported application fixes.

Successful API fixture `b45e8674-f665-4677-97c7-27db7fa9429e`: SQL confirmed one soft-deleted employee and six soft-deleted component rows (three omitted, three re-added then deleted). Interrupted-harness fixture `dfb30775-defe-44cd-99b9-32b3ce934656` was also soft-deleted, not physically removed. No reset or original data rewrite.

## Actual rendered browser flow

Left the user's separate Omar edit tab untouched. Used a new background tab and synthetic fixture `2110d769-5356-48bf-bc1c-1dc55e1be580`, Browser Acceptance browser-mxit4748:

1. Created with Engineering, hire2026-03-31, base10000.00, Transport1000.00, Housing500.00 and Loan repayment100.00. Correct saved summary; back-to-list/search found it.
2. March2026 displayed every item and11500.00/800.00/500.00/100.00/10100.00 totals. Changing month cleared the old result; February showed clear prehire feedback.
3. Edit populated inputs; changed department to Finance and Transport1250.00. Saved summary/list correct; same-month calculation became11750.00/850.00/500.00/100.00/10300.00.
4. Set only this fixture Inactive; clear current-status rejection. Deletion cancellation preserved it; confirmation removed it, refreshed/focused results. Its previously observed payslip URL then showed not-found feedback.

SQL confirmed one deleted browser employee with three deleted component rows. All original three employees remain unmodified (UpdatedOn null/IsDeleted false), salary total31000.50. Shared catalogs remain three departments/four types. No original employee was edited/deleted by the coordinator.

## Rendered accessibility and layout

Real Chromium AXE used WCAG2A/AA and2.1AA tags:

| Screen/state | Passing checks | Violations | Incomplete |
| --- | --- | --- | --- |
| Current create form | 20 | 0 | 0 |
| Edit changed inputs | 20 | 0 | 0 |
| List with actions | 26 | 0 | 0 |
| Itemized payslip | 23 | 0 | 0 |
| Payslip390x844 | 23 | 0 | 0 |
| List390x844 | 26 | 0 | 0 |

Narrow client/scroll widths both375; no horizontal overflow. Visually inspected narrow payslip and observed save/calculation/deletion focus. Earlier invalid mixed-item create scans also passed0/0. This is focused automated/manual smoke coverage, not full manual WCAG certification. The earlier jsdom probe's incomplete contrast check is not represented as a browser pass.

## Cleanup and remaining gates

Reset viewport and closed only the test tab. Stopped API8867/frontend8892 before removing temporary assets so HMR would not reload the user's separate edit form. Ctrl+C exit1 denotes shutdown, not failed builds; no5100/4200 listeners remained. Removed only owned public asset/index tag; index diff/root worktree clean before this record. No temporary asset or dependency committed.

Merger executions separately passed both builds,111/111 xUnit,56/56 regressions,27/27 frontend and EF checks (merge-ticket-5.md). #6 fresh setup/documentation and final separate Standards/Spec review/remediation remain pending at this checkpoint. Human authorship/submission artifacts are not fabricated.
