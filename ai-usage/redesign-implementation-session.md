# Four-entity redesign implementation session

Started 2026-12-10 (Africa/Cairo). Assistant: Codex. Status: authorized local implementation in progress. This factual prompt/session record is not an exported full chat transcript.

## User authorization

```text
Approved. Proceed with the domain redesign.

- Finalize the updated documentation and ADR-0003.
- Update the six existing GitHub issues to reflect the approved four-entity model.
- Preserve issue numbers, labels, and blocking dependencies.
- Commit the documentation changes separately on the existing integration branch.
- Ensure all implementer subagents receive the revised specification and ADR-0003.
- Adapt issue #1 and verify its acceptance criteria before resuming issue #2.
- Preserve and adapt the existing partial implementation of issue #2.
- Resume the implement-spec workflow using TDD and the existing dependency graph.
- Run affected builds, tests, and migration verification.

Do not restart the project from scratch, discard existing work, reset databases, or create duplicate issues.

Preserve all approved business decisions except the superseded entity design in BA-006.

Local commits and merges into the integration branch are authorized.

Do not push, create pull requests, merge into develop or main, or close GitHub issues until explicitly approved.

Never publish or attach the confidential assessment PDF.

Report the final implementation status, commits, actual test results, and any remaining limitations.
```

## Workflow and tools

- Finalize approved redesign docs/ADR-0003 and commit those changes separately on existing integration/employee-payroll. Preserve original review checkpoint records.
- Update only the six existing issue bodies, preserving numbers, labels, open states, and blocker relationships. Cached issue snapshots are refreshed after verification.
- Resume implement-spec using fresh implementers, isolated existing/new worktrees, TDD, incremental merger agents, and final separate standards/spec reviews with remediation. Every implementer must read revised specification and ADR-0003 before coding. Original checkout is reserved for serialized integration work.
- Use implement-spec, tdd, and final code-review skills from C:/Users/Shehab/.agents/skills; Angular implementers also use applicable Angular skills. Preserve KISS/YAGNI and approved scope.
- GitHub connector/available CLI or signed-in browser for authorized issue edits; Codex tools for Git/worktrees, code edits, multi-agent coordination, actual builds/tests and local SQL/browser acceptance. Record exact tools/fallbacks and results as used; no secrets or confidential PDF content.
- Preserve #2's existing tracked/untracked WIP, including old-model migration, before adapting it. Do not reset databases or rewrite applied migration history. #1 acceptance precedes #2 resumption; then #3/#4/#5 can run concurrently, followed by #6 and final review.

Actual progress, commit IDs, verification, and remaining limitations are recorded below as they occur. At authorization, integration HEAD is 0ced9ed, #1 feature HEAD ac44e22, and #2 is uncommitted partial work on its existing branch.

## Resumption checkpoint

- Finalized revised requirements/specification/handoff/README and accepted ADR-0003, retaining the historical review record and superseded ADR-0002. Separate documentation-only commit: `b63e7db4ccfb52a9aa28462e2269e4fdc91f79a5` (14 Markdown files; no application source or PDF).
- GitHub connector `update_issue` returned 403 Resource not accessible by integration. `gh` was unavailable. Used the computer-use skill and signed-in Chrome through cua_repl to edit only issue descriptions; no new issue, comment, label, relationship, state change, branch, PR, or push.
- All six issue bodies were saved in place and fetched again through the GitHub connector. Each body exactly matches the approved-scope rewrite; each remains open with its original ready-for-agent label and unchanged textual blocker list. Native relationship controls were not edited; the UI still showed the original dependencies (including #6 blocked by #3/#4/#5).
- Original acceptance criteria and essential tests were preserved, with redesign scope/acceptance/tests added and the former entity constraint replaced by BA-006/ADR-0003. Existing numbers/titles remain unchanged. Refreshed revised snapshots are in external coordination storage, without the confidential PDF.
- Fresh #1 redesign implementer Hegel was started in the existing clean #1 worktree, instructed to merge the finalized documentation and read revised spec/ADR-0003 before TDD. Its task includes a data-preserving forward department migration, actual backend/frontend tests/builds, and serial verification on the existing isolated acceptance database. No #2 implementation has resumed yet.
- Revised shared coordination instructions supersede historical pause banners. Every subsequent implementer must read the revised specification, ADR-0003, assigned revised issue, and applicable instructions/skills; no old-model issue snapshot is authoritative.

## Issue #1 gate completed before #2 resumption

- Fresh implementer Hegel adapted the existing #1 worktree with TDD and retained applied history/data: feature `cc03296`, current-integration merge `8be9833`, final evidence `f21a515`. Separate read-only reviewer Hume reported no concrete #1 acceptance gaps; no changes were made by that reviewer.
- Fresh merger Meitner integrated the verified feature as `2b99865`, then committed integrated verification record `bb7cb9d464d12d6dbd69ef9509b88d7d2943ec25`. Integrated backend build passed with the existing CS8618 warning; xUnit 12/12, executable regressions 47/47, Angular tests 5/5, frontend production build, and EF pending-model check passed. No pending model changes.
- Department forward migration was applied after InitialEmployeeBrowse to the existing isolated acceptance database. Coordinator independently checked all 3 original employees, expected department assignments, no orphan references, required DepartmentId, and FK NO_ACTION. Implementer separately recorded exact value/audit preservation, rollback upgrade/constraint/seed tests, API/browser smoke, and focused AXE results; see its per-ticket record rather than treating these as coordinator executions.
- Coordinator API gate ran after integration merge 2b99865 using the verified f21a515 build; `git diff f21a515 HEAD -- BackEnd FrontEnd` was empty. Department ID/name/no old field, trimmed uppercase search, two-page navigation, exact monetary strings, unmatched search, and 400 Problem Details all passed. Ephemeral secret remained process-only. API session 5565 was intentionally stopped with Ctrl+C; exit 1 is deliberate shutdown, not a failed build/test.
- Only after that accepted integration gate, fresh implementer Planck was assigned the existing dirty #2 worktree with explicit instructions to inspect/checkpoint its original partial source/tests/migration before merging the revised integration, preserving applicable work and replacing only superseded active schema. It received revised specification, ADR-0003, updated issue snapshot, and the #1 gate record. #3–#6 have not started.
- Coordinator prepared an external API acceptance script for the final full application using independently worked reference totals and public CRUD/payslip contracts. It has not run yet; it is not claimed as passing or as feature TDD evidence.
