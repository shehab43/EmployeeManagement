# Domain Docs

Engineering skills should consume this repository's domain documentation using
the following rules.

## Before exploring, read these

- `GLOSSARY.md` at the repository root, when it exists.
- Relevant ADRs under `docs/adr/`, when they exist.

If these files do not exist, proceed without treating their absence as an issue.

## File structure

This is a single-context repository:

```text
/
├── GLOSSARY.md
├── docs/adr/
└── ...
```

## Use the glossary vocabulary

When naming a domain concept in issue titles, proposals, hypotheses, or tests,
use the term defined in `GLOSSARY.md`. If a needed concept is missing, note the
gap for domain modeling rather than silently introducing competing terminology.

## Flag ADR conflicts

If proposed work contradicts an existing ADR, surface the conflict explicitly
instead of silently overriding the decision.
