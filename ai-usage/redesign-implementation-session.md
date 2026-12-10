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
