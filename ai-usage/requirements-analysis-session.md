# Requirements analysis and domain modeling session

Date: 2026-12-10. Assistant: Codex. Status: requirements analysis concluded; specification handoff prepared.

Subsequent decision: the user approved a four-entity redesign of BA-006 on 2026-12-10; see [the redesign session](domain-redesign-session.md) and ADR-0003. Original prompts/approvals below remain historical records and do not override the revised model.

## User prompt

```text
$grill-with-docs

Read the assessment document at `docs/Interface_Code_Assessment_2026.pdf`.

Follow all applicable AGENTS.md instructions and the Matt Pocock skills configuration under `docs/agents/`.

Start the requirements analysis and domain modeling session.

- Inspect the existing codebase before asking questions.
- Ask one question at a time.
- Provide your recommended answer and explain why.
- Wait for my approval before moving to the next question.
- Distinguish explicit requirements from proposed assumptions.
- Update GLOSSARY.md progressively.
- Create ADRs for significant approved architectural decisions.
- Avoid overengineering.
- Prioritize mandatory assessment requirements.

Do not implement business logic, modify source code, create GitHub issues, commit, or push changes during this phase.
```

## Skills, instructions, and tools

- grill-with-docs: composes grilling and domain-modeling. Local source: C:/Users/Shehab/.agents/skills/grill-with-docs/SKILL.md.
- grilling: probes unresolved decisions and recommends answers. Local source: C:/Users/Shehab/.agents/skills/grilling/SKILL.md. The user's one-question-at-a-time instruction overrides the skill's multi-question rounds.
- domain-modeling: records resolved business vocabulary progressively and reserves ADRs for consequential decisions. Local source: C:/Users/Shehab/.agents/skills/domain-modeling/SKILL.md; glossary and ADR format references were read.
- pdf skill: guided complete visual reading of the five assessment pages. Source: C:/Users/Shehab/.codex/plugins/cache/openai-primary-runtime/pdf/26.1208.11412/skills/pdf/SKILL.md.
- Root AGENTS.md, BackEnd/AGENTS.md, FrontEnd/EmployeeManagement/AGENTS.md, and docs/agents/*.md: repository constraints and domain-document conventions.
- Codex functions/exec_command: read local files and inspect Git state/code structure; apply_patch: author documentation; view_image: inspect rendered PDF pages.
- Bundled Poppler pdfinfo/pdftoppm: inspect metadata and render assessment pages to temporary images outside the repository. Python and pdftotext were unavailable; neither was needed for visual reading.
- Codex app update_running_summary: label the ongoing requirements-analysis objective.

## Work recorded so far

- Read all five assessment pages and inspected the backend/frontend foundations and test runner.
- AI-authored docs/requirements-analysis.md separates assessment requirements, codebase facts, and open decisions.
- AI-authored GLOSSARY.md began with assessment-defined terminology/formulas and now includes the user's approved tax, payslip, employee-status, hire-month eligibility, and full-month amount terminology through Q5.
- AI-authored README.md records the approved assumptions and historical-reproducibility limitation, distinguishing intended behavior from implemented features.
- ADR-0001 records the approved Q2 scope and persistence-independent calculation boundary.
- ADR-0002 records the later explicitly selected itemized-input schema and its trade-off against aggregate totals.
- No source code or business logic authored or modified; no GitHub issue, commit, or push performed.
- No builds or tests executed; this is a documentation phase.

This is a prompt and session record for the current analysis, not a claimed export of the full chat or a record of earlier work. Preserve the full chat export/share link for submission as the assessment requests.

## Q1: Monthly income-tax basis

Assistant recommendation: apply progressive brackets directly to monthly gross pay including all allowances, without annualizing; social insurance and other deductions do not reduce the tax base.

User response:

```text
Yes. Apply progressive income tax directly to the employee's monthly gross salary, including all allowances, without annualizing.

Tax brackets must represent monthly income thresholds and be configurable.

Apply each tax rate only to the portion of gross salary that falls within its corresponding bracket.

Calculate income tax before subtracting social insurance and other deductions.

Document this as an approved business assumption, update the glossary, and proceed to the next question.
```

Recorded as BA-001 in docs/requirements-analysis.md and reflected in the glossary's Income tax, Taxable monthly income, and Progressive tax bracket definitions. No architectural change or ADR resulted.

## Q2: On-demand payslips and historical data

Assistant recommendation: calculate payslips on demand using current employee data and payroll configuration without historical snapshots. Recalculating the same month after salary/configuration changes may change the result.

User response:

```text
Yes. Calculate payslips on demand using the current employee data and payroll configuration, without persisting historical snapshots.

The requested month identifies the payroll period but does not restore historical employee salaries or configuration values.

Treat the generated payslip as a calculation result, not a finalized payroll record.

Keep the payroll calculation logic independent of persistence so that historical snapshots can be introduced in the future without rewriting the calculation engine.

Document this decision as an approved assumption and known limitation in the README.

Update the glossary and proceed to the next question.
```

Recorded as BA-002 in docs/requirements-analysis.md and README.md; updated Payslip and added Payroll period in GLOSSARY.md. Created ADR-0001 for the approved scope and persistence-independent calculation boundary. No implementation performed.

## Q3: Inactive, deleted, and nonexistent employees

Assistant recommendation: reject calculation for currently Inactive employees with a business failure mapped to HTTP 409, including requests for earlier periods.

User response:

```text
Yes, approved.

Payslip calculation must be rejected when the employee's current status is Inactive, regardless of the requested payroll month.

Return an expected business failure using the existing Result Pattern with the error code `Employee.Inactive`, mapped to HTTP 409 Conflict.

Soft-deleted or nonexistent employees must return HTTP 404 Not Found.

This rule must be enforced by the backend, not only by the frontend.

Document this as BA-003, update the requirements analysis, glossary, and README as appropriate, and include the relevant test scenarios.

Proceed to the next question.
```

Recorded BA-003 and planned verification scenarios in docs/requirements-analysis.md; updated README.md and employee vocabulary in GLOSSARY.md. Read the existing Error/ErrorType and ProblemDetailsMapper source to confirm the proposed classifications map to the approved HTTP statuses. No source code changed, tests implemented, or tests executed; no new ADR was needed.

## Q4: Payroll periods before hire month

Assistant recommendation: reject payroll months earlier than the employee's hire month with `Employee.NotYetHired`/409; discuss partial-month amounts separately.

User response (blank-line spacing normalized):

```text
Yes, approved.

Reject payslip calculations when the requested payroll month is earlier than the employee's hire month.

Compare the payroll year and month rather than the exact hire date.

Return an expected business failure using the existing Result Pattern:
- Error code: `Employee.NotYetHired`
- HTTP status: 409 Conflict

The employee's hire month itself must pass this eligibility check, subject to other eligibility rules.

Do not introduce salary proration rules yet. Partial-month salary calculation will be discussed separately.

Document this decision as BA-004, update the requirements analysis, glossary, and README as appropriate, and include the relevant boundary test scenarios.

Proceed to the next question.
```

Recorded BA-004 with planned boundary tests in docs/requirements-analysis.md; updated README.md and added Hire date/Hire month to GLOSSARY.md. Covered hire-day extremes, adjacent months, year transitions, matching month numbers across different years, leap-day hiring, and interaction with BA-003. No salary proration rule was recorded, no source changed, and no tests were implemented or executed. No new ADR was needed.

## Q5: Full monthly amounts without proration

Assistant recommendation: use full monthly base salary and fixed allowances in the hire month without daily proration to keep scope focused on the assessment's monthly calculations.

User response:

```text
Yes, approved.

Use the full monthly base salary and fixed allowances for every eligible payroll month, including the employee's hire month, regardless of the actual hiring day.

Do not apply daily proration, working-day calculations, attendance-based adjustments, or partial-month deductions.

Preserve all previously approved employee eligibility rules.

Keep the payroll calculation logic extensible so that salary proration can be introduced in the future without rewriting the core calculation engine. Do not implement unnecessary abstractions for this future requirement.

Document this decision as BA-005, update the requirements analysis, glossary, and README as appropriate, and include the relevant boundary test scenarios.

Proceed to the next question.
```

Recorded BA-005 and planned boundary scenarios in docs/requirements-analysis.md; updated README.md and glossary definitions of Base monthly salary and Allowance, and added Salary proration. Updated earlier open-decision notes to point to the subsequent approval. Documented simple separation of monetary inputs from the calculation engine without speculative proration abstractions. No new ADR, source implementation, build, or test execution resulted.

Q6 proposed allowing future payroll months. The user did not approve or reject that rule; the question was subsequently withdrawn from the interview queue in the scope review below.

## Scope correction after Q5

User instruction (blank-line spacing normalized):

```text
Before continuing the requirements analysis, we need to tighten the project scope.

The assessment document is our single source of truth. This is a time-boxed technical assessment, not a production-grade HR or payroll system.

Follow these rules for the remainder of the grill-with-docs session:
- Prioritize explicit assessment requirements.
- Ask questions only when an ambiguity materially affects the implementation, correctness, or acceptance criteria of a required feature.
- Do not explore hypothetical business scenarios that are outside the assessment scope.
- Do not introduce additional features, workflows, entities, abstractions, or architectural patterns without a concrete requirement.
- Apply KISS and YAGNI.
- Use the simplest reasonable assumptions when clarification is not essential.
- Avoid unnecessary ADRs and repetitive documentation.
- Review the previously approved assumptions and identify any unnecessary scope expansion or complexity. Do not remove approved decisions without my confirmation.
- Focus testing on explicit requirements, calculation correctness, and meaningful boundary cases.

Do not continue asking questions merely to make the specification exhaustive.

Once all essential ambiguities are resolved, conclude the requirements analysis and prepare for the specification phase.

Do not implement any code yet.
```

Reviewed BA-001 through BA-005 and retained every approved decision. Identified BA-004 as a small approved addition beyond the PDF, overlapping planned tests/documentation as analysis overhead, and ADR-0001 as partially duplicative. Retained the ADR without adding another. Updated the requirements analysis with the scope review and limited interview queue to payroll input source, rounding, and insurance-cap meaning. Routine defaults will be handled in the specification. No business defaults were approved by silence, and Q6 was not recorded as approved. No glossary change was needed because this correction does not resolve a domain term.

The next essential question proposed two employee-level monthly totals. The user rejected that proposal and selected the itemized model recorded below.

## BA-006: Itemized payroll inputs

User response (blank-line spacing normalized):

```text
No. I prefer itemized allowances and deductions rather than storing two aggregated totals on the Employee entity.

Use the following entities:
- Employee
- AllowanceType
- EmployeeAllowance
- DeductionType
- EmployeeDeduction

Allowance and deduction types should be reusable across employees, while each employee has their own fixed monthly amounts.

The payroll calculator must aggregate these amounts when calculating gross and net salary, and the payslip must display each allowance and deduction individually.

Income tax and social insurance remain calculated deductions and must not be stored as employee deduction items.

Prevent duplicate allowance or deduction types for the same employee and validate that amounts are non-negative.

Keep the implementation simple. Do not introduce historical records, effective dates, percentage-based allowances, approval workflows, or unnecessary abstractions.

Document this decision and continue with essential assessment requirements only.
```

Recorded BA-006, focused verification scenarios, domain vocabulary, and the README summary. Created a short ADR-0002 because the deliberately selected schema is a consequential modeling trade-off against the aggregate proposal. The rejected proposal is not an approved assumption, and all previous approvals remain unchanged. No source implementation, build, test execution, issue creation, commit, or push occurred.

## BA-007: Monetary precision and rounding

User response:

```text
Yes, approved.

- Use decimal for all monetary calculations.
- Validate monetary inputs to accept a maximum of two decimal places.
- Sum all unrounded progressive tax bracket contributions before rounding the total income tax.
- Round the calculated social insurance once.
- Use Math.Round(amount, 2, MidpointRounding.AwayFromZero).
- Calculate net salary using rounded income tax, rounded social insurance, and itemized monetary inputs.
- Ensure all displayed payslip amounts reconcile exactly.
- Apply consistent monetary precision in the database.
- Include unit tests for midpoint rounding, tax bracket aggregation, and payslip reconciliation.

Keep the implementation straightforward without introducing unnecessary rounding services or abstractions.

Document the approved rounding policy and proceed with essential assessment requirements only.
```

Recorded BA-007 with focused unit-test scenarios, updated the README and glossary, and reduced the essential interview queue to insurance-cap interpretation. No additional ADR or rounding abstraction was introduced. Tests are documented only; no source implementation, build, test execution, issue creation, commit, or push occurred.

## BA-008 and analysis conclusion

The final question proposed interpreting the cap as a maximum monthly deduction. The user instead directed simple insurance, a default-disabled optional cap, and conclusion of the analysis:

```text
Keep the social insurance calculation as simple as possible.

Calculate social insurance as a configurable percentage of the employee's base salary.

Support the optional cap only because it is mentioned in the assessment, but leave it disabled by default.

Do not introduce additional entities, management screens, services, or complex insurance rules.

Conclude the requirements analysis and prepare for the specification phase. Do not expand the assessment scope or introduce additional business scenarios.
```

Recorded BA-008, updated README/glossary, marked the analysis complete, and prepared docs/specification-handoff.md. The maximum-deduction-cap interpretation is identified as a simple specification default selected under the user's prior scope instruction, not misrepresented as an explicit requirement or separately approved response. The cap is absent/null by default. All previously approved assumptions are preserved, no new ADR or additional business scenario was introduced, and no further interview question is pending.

No source implementation, build, test execution, GitHub issue, commit, or push occurred. The pre-existing .gitignore change was left untouched. This AI-authored session record and handoff remain documentation artifacts; retain the actual full chat export/share link for submission.
