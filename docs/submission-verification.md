# Submission verification — 2026-12-11

Functional source verified: af9f8c1, integrating issues #1–#5. Issue #6 changes documentation only. The durable [coordinator acceptance record](../ai-usage/integrated-acceptance.md) was committed at c74ba67. Final independent Standards/Spec review and any remediation remain subsequent gates; no issue closure, push, PR or submission is claimed.

## Checks executed by the #6 continuation

| Check | Actual result |
| --- | --- |
| `dotnet build BackEnd/EmployeeManagement.sln --no-restore --nologo` | PASS, 0 warnings/errors in this incremental build |
| `dotnet test BackEnd/Unit.Tests/Unit.Tests.csproj --no-build --nologo` | PASS, 111/111, 0 skipped |
| `dotnet run --project BackEnd/Application.Tests/Application.Tests.csproj --no-build` | PASS, 56/56 |
| `npm test -- --watch=false` in FrontEnd/EmployeeManagement | PASS, 27/27 in 5 files |
| `npm run build` in FrontEnd/EmployeeManagement | PASS, initial browser bundle 294.22 kB, 0 prerendered routes |
| EF CLI 10.0.7 `migrations has-pending-model-changes` | PASS, no model changes |
| EF `migrations list` against both fresh databases | All three migrations applied; none pending |
| Seed-enabled startup on isolated port 5101 | PASS; repeated startup on b0099681 retains samples; live GET/OpenAPI checks pass |
| Existing SQL retention/constraint probes via external adapted runner | PASS; assertions retained, fixtures rolled back |

No source defect was found requiring a new test or code change. Existing regression coverage remains intact. A clean build can still emit the pre-existing CS8618 AutoMapperExtensions.Mapper warning; startup emits the template AutoMapper development-license warning.

## Fresh setup and upgrade

Both databases remain on localhost SQL Server, integrated authentication; neither was dropped/reset:

- `EmployeePayroll_Fresh_20261211_b0099681`: recovered prior implementer evidence records absent-name check, initial migration, transactional department upgrade regression/rollback, and full forward upgrade. The continuation inspected all three migrations and ran actual seed/constraint/retention probes, two seed-enabled startups, real GETs and OpenAPI checks. Retained 3 employees, total salary 31000.50, no updates/deletions, 3 departments, 4 types, 0 components.
- `EmployeePayroll_Fresh_20261211_c63e41d2`: created only after an actual absent-name check, before recovered prior evidence arrived. Initial migration, transactional forward-upgrade regression, remaining forward migrations, EF model/list checks, seed-enabled startup and real GET passed. Retained the same 3/3/4/0 counts and 31000.50 salary sum with unchanged audits. It was not necessary to reset either database.

The regression compares retained fields/audits/money/deletion and custom, case-equivalent, empty legacy department meanings, then rolls back its fixtures/schema change before the real forward migration. SQL checks exercise required/trusted non-cascading department FK and unique case-insensitive catalog names. The external runner also verifies repeated seeds retain modified/deleted rows and catalog audits, maximum decimal values/zero/shared types, atomicity, mapped conflicts, reserved deleted email, restricted component FKs, active uniqueness, amount/kind and calculated-item constraints. All fixture mutations roll back.

The historical SQL runners hard-code the coordinator database. External copies changed only database guards/project paths; repository tests were not weakened. The continuation never wrote to the coordinator database or used its ports. An SQLCMD `-i` invocation failed before connecting with an `-E`/`-U/-P` argument error; piping the same external SQL through stdin succeeded. This was a harness invocation correction, not an application change.

## Coordinator public API acceptance (attributed)

Main's actual `api-acceptance.ps1` exited 0 against its separately owned `EmployeePayroll_Acceptance_20261210_1a2604f`. It verified catalogs; create/detail/search/paging; duplicate-email and invalid-input responses; strict periods; exact reference money/reconciliation; prehire and Inactive precedence; atomic failed updates; immediate department consistency; current-data recalculation; empty/re-added components; soft deletion, 404s and reserved email. Main corrected its JSON parser to `ConvertFrom-Json -AsHashtable` after an initial harness failure, then reran successfully. Its original three employees and catalog values remained unchanged. These are coordinator results, not #6-executed API acceptance.

## Coordinator browser and rendered AXE (attributed)

Main completed a real browser create/search/edit/recalculate/prehire/Inactive/delete-cancel/delete-confirm/deleted-feedback flow with only synthetic fixture `2110d769-5356-48bf-bc1c-1dc55e1be580`. Reference totals were gross/tax/insurance/net 11500/800/500/10100, then Transport 1250 gave 11750/850/500/10300. Saved department/items and current eligibility agreed. Original employee records remained intact. The user's original Omar edit tab was untouched; main's separate background tab was closed.

Rendered AXE WCAG 2 A/AA and 2.1 AA scans: create 20 passing checks, edit 20, list 26, payslip 23, mobile list 26 and mobile payslip 23; **every scan had 0 violations and 0 incomplete checks**. At 390×844, root client/scroll widths were both 375: no horizontal overflow. Main observed focus during submit/update/calculation/delete and visually inspected mobile payslip. This focused smoke/automated coverage is not full manual WCAG certification.

Main stopped its API/frontend before removing the exact temporary AXE tag/asset to avoid HMR affecting the original user form. It reported root index clean, temporary asset removed and no 5100/4200 listeners. Ctrl+C exit 1 was intentional shutdown. #6 temporary hosts also stop after checks; no temporary runtime tooling is committed.

## Submission limitations

The app uses current data/configuration, illustrative rules and full-month amounts; it stores no historical/finalized payslip. Login/authorization workflows, deployment and optional features remain out of scope. OpenAPI serves the mandatory operations, statuses and monetary string descriptions in Development; nullable schema annotations do not replace required-field runtime validation.

AI records are accurate prompt/implementation summaries, not a complete chat export. Human handwritten-code authorship, a share link/full export, and any assessment requirement depending on those artifacts cannot be asserted without the submitter's evidence. The confidential PDF is excluded. Final independent reviews/remediation and merger integration are still required. See the [#6 record](../ai-usage/implementation-ticket-6.md) and per-ticket history for provenance.
