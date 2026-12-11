# AGENTS.md

## Agent skills

### Issue tracker

Issues are tracked in GitHub Issues. See `docs/agents/issue-tracker.md`.

### Triage labels

Uses the default labels: `needs-triage`, `needs-info`, `ready-for-agent`,
`ready-for-human`, and `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

Uses a single-context layout with root `GLOSSARY.md` and `docs/adr/`.
See `docs/agents/domain.md`.

## 1. Project Overview

Employee Management and Payroll Calculation is a full-stack application developed for the Interface Full-Stack Code Assessment.

The project prioritizes maintainability, readability, scalability, testability, security, and correctness over unnecessary complexity.

## 2. Project Structure

- `BackEnd/`: ASP.NET Core Web API following Clean Architecture and CQRS.
- `FrontEnd/EmployeeManagement/`: Angular application.
- `docs/`: Project requirements, architectural documentation, and technical decisions.
- `ai-usage/`: AI usage records, prompts, sessions, and skills.
- `GLOSSARY.md`: Shared business terminology.
- `README.md`: Project documentation and setup instructions.

## 3. Instruction Hierarchy

- Follow this file for repository-wide instructions.
- Follow the nearest applicable `AGENTS.md` for technology-specific instructions.
- For backend validation or repository changes, apply the mandatory conventions in `BackEnd/AGENTS.md` sections 5 and 9.
- Read relevant documentation before implementing a feature.
- Use `GLOSSARY.md` as the source of truth for established business terminology.
- Do not silently override documented architectural decisions.
- Report conflicting requirements or instructions before proceeding with affected changes.

## 4. General Development Principles

- Follow SOLID, DRY, KISS, and YAGNI.
- Prefer simple, explicit, and maintainable solutions.
- Avoid premature optimization and unnecessary abstractions.
- Prefer composition over inheritance where appropriate.
- Use meaningful and consistent naming.
- Keep methods and classes focused on a single responsibility.
- Prefer self-explanatory code over unnecessary comments.
- Reuse existing implementations when appropriate.
- Fix root causes rather than masking symptoms.
- Do not introduce external libraries without a clear technical justification.

## 5. Architecture Rules

- Preserve the existing Clean Architecture boundaries.
- Preserve CQRS and MediatR for backend use cases.
- Keep business logic independent of frameworks, persistence, and presentation concerns.
- Keep business rules out of controllers and frontend components.
- Depend on abstractions rather than infrastructure implementations.
- Preserve the existing architectural decisions unless explicitly approved otherwise.
- Do not introduce microservices, distributed systems, or unnecessary architectural complexity.

## 6. Development Workflow

Before implementation:

1. Inspect the relevant existing code.
2. Read the applicable instructions and documentation.
3. Understand the requirements and acceptance criteria.
4. Identify ambiguities, dependencies, risks, and edge cases.
5. Propose an implementation approach for non-trivial changes.

During implementation:

1. Make focused and incremental changes.
2. Follow the existing architectural boundaries.
3. Avoid modifying unrelated files.
4. Validate inputs and handle expected failures explicitly.
5. Add appropriate tests alongside the implementation.

After implementation:

1. Build the affected projects.
2. Run relevant tests.
3. Review the changes for correctness, security, and maintainability.
4. Report the results and remaining limitations.
5. Update relevant documentation.

## 7. Business Rules

- Never invent business requirements.
- Do not silently make decisions that affect payroll calculations, employee eligibility, or financial correctness.
- Document approved business assumptions and decisions.
- Use `decimal` for monetary calculations in the backend.
- Apply explicit and documented rounding rules.
- Keep configurable business rules separate from their execution logic.
- Treat the backend as the authoritative source for business calculations and validation.

## 8. Testing Requirements

- Business logic must be testable in isolation.
- Add unit tests for new or changed business rules.
- Cover happy paths, invalid inputs, boundary conditions, and relevant failure scenarios.
- Unit tests must not depend on external databases or network services.
- Do not modify tests merely to hide implementation defects.
- Do not skip or disable failing tests without explicit approval.
- Never claim that tests passed unless they were actually executed successfully.

## 9. Security Requirements

- Never commit secrets, credentials, access tokens, or private keys.
- Use environment variables, .NET User Secrets, or other appropriate configuration mechanisms.
- Never trust client-side validation alone.
- Enforce authentication and authorization on the server when applicable.
- Do not expose internal exception details to clients.
- Avoid logging sensitive employee, authentication, or payroll information.
- Review new dependencies and security-sensitive changes carefully.

## 10. Git Workflow

- `main`: Stable project baseline.
- `develop`: Integration branch.
- `feature/*`: New functionality.
- `fix/*`: Bug fixes.
- `refactor/*`: Architectural and code improvements.
- `chore/*`: Configuration and maintenance.
- `docs/*`: Documentation changes.
- `test/*`: Testing improvements.

Rules:

- Make small, focused, meaningful changes.
- Use Conventional Commit messages.
- Do not commit or push without explicit user approval.
- Do not merge branches without explicit user approval.
- Do not rewrite Git history or force-push without explicit user approval.
- Never discard unrelated user changes.

## 11. AI Usage and Transparency

AI-assisted development is permitted, but its usage must be transparent and documented.

- Record relevant AI prompts and sessions in `ai-usage/`.
- Document AI-assisted improvements to the initial base template.
- Document which parts of the project were AI-generated or AI-assisted.
- Record any AI skills, custom instructions, commands, MCP servers, plugins, or extensions used.
- Explain the purpose of each tool or skill.
- Preserve accurate records of the development process.
- Never fabricate AI usage records or test results.
- Generated code must be understandable, reviewable, and explainable by the developer.

## 12. Definition of Done

A task is complete only when:

- Its acceptance criteria are satisfied.
- The implementation follows the applicable architecture and coding rules.
- Validation and error handling are implemented where appropriate.
- Relevant edge cases are handled.
- Appropriate tests are added or updated.
- The affected projects build successfully.
- Relevant tests pass.
- No sensitive information is introduced.
- Relevant documentation is updated.
- Remaining limitations are explicitly reported.

## 13. Prohibited Actions

Unless explicitly requested:

- Do not change the selected technology stack.
- Do not redesign the entire application.
- Do not introduce unrelated features.
- Do not weaken validation, security, or architectural boundaries.
- Do not introduce unnecessary packages or infrastructure.
- Do not perform destructive database operations.
- Do not delete or overwrite unrelated user changes.
- Do not commit, push, merge, or deploy changes.

## 14. Final Task Report

After completing a task, provide:

1. Summary of implemented changes.
2. Created, modified, and deleted files.
3. Important architectural and business decisions.
4. Build results.
5. Test results.
6. Remaining issues, risks, or limitations.

Be concise, factual, and transparent.
