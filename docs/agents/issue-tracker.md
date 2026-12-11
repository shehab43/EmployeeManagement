# Issue tracker: GitHub

Issues and specs for this repo live as GitHub issues in `shehab43/EmployeeManagement`.
Use the `gh` CLI for issue operations when it is available.

## Conventions

- Create an issue with `gh issue create --title "..." --body "..."`.
- Read an issue with `gh issue view <number> --json number,title,body,labels,comments`.
- List issues with `gh issue list --state open` and appropriate label filters.
- Apply or remove labels with `gh issue edit <number> --add-label "..."` or `--remove-label "..."`.
- Comment with `gh issue comment <number> --body "..."`.
- Close only after posting the resolution comment.

## Pull requests as a triage surface

PRs are not treated as a request surface for triage.

## When a skill says “publish to the issue tracker”

Create a GitHub issue in this repository.
