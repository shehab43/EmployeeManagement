# Architecture and dependency choices

Domain contains Employee, Department, PayComponentType and EmployeePayComponent, their rules, and the pure decimal PayrollCalculator. Template User remains an unrelated access identity. Employee has required DepartmentId; each shared type owns its Allowance/Deduction kind; the employee/type pair supplies a fixed non-negative monthly amount. No payroll configuration/history entities are persisted. See [ADR-0003](adr/0003-unified-pay-components-and-departments.md) and the [glossary](../GLOSSARY.md).

Application depends on Domain. MediatR commands/queries orchestrate existing repository contracts. FluentValidation and domain invariants reject invalid input. The command transaction pipeline owns save/commit/rollback; queries bypass it. Tracked editing synchronizes components, retaining matching rows and soft-deleting omissions. Deletion submits the employee/current items to the established persistence workflow.

Infrastructure implements EF Core/SQL Server repositories, pagination and ITransactionManager over one scoped ApplicationDbContext. The context centralizes UTC audits, soft deletion and query filters. Required FKs restrict destructive cascades; indexes enforce case-insensitive department/type/email uniqueness and active employee/type uniqueness. Deleted emails remain reserved. Money columns are decimal(18,2). Explicit forward migrations and retaining seeds preserve data. Sensitive EF parameter/constraint-value logging is disabled.

Web.Api controllers map transport contracts and dispatch MediatR. Standard decimal parsing/formatting stays at this boundary; monetary strings preserve SQL's supported range in JavaScript. Existing Result/Problem Details mapping supplies safe field errors/statuses. PayrollOptions/TaxBracketOptions bind illustrative appsettings rules with ValidateOnStart; composition supplies plain PayrollRules to the calculator. The calculator has no EF, HTTP, IConfiguration or IOptions dependency. Rules follow [BA-001–BA-008](../README.md#approved-business-assumptions) and [ADR-0001](adr/0001-on-demand-payslip-calculations.md).

Angular standalone routes provide list, shared create/edit form and payslip. Local Signals/Signal Forms hold state; Angular Services and HttpClient/RxJS handle API communication, cancellation and stale requests. Money stays textual and payroll is calculated by the backend. Errors retain inputs, associate field messages and manage focus. No NgRx is used.

## Dependencies and limits

ASP.NET Core/EF Core SQL Server supply hosting/persistence; MediatR preserves CQRS and transaction/validation pipelines; FluentValidation supplies application validation. AutoMapper, JWT/BCrypt, logging and OpenAPI/Swagger/Scalar support come from the template; employee/payroll adds no authentication workflow. The AutoMapper development warning/production-license limitation is disclosed in README.

Angular/router/forms/HttpClient, RxJS, the existing SSR/Express build and Tailwind/PostCSS remain the frontend toolchain. xUnit supplies isolated mainstream unit tests; executable tests retain SQLite relational/HTTP regressions; Vitest/jsdom supply frontend tests. Rendered AXE scans use temporary external tooling without a runtime dependency. Per-ticket records identify prior dependency additions. Issue #6 adds no package, framework, runtime feature or migration.

Authentication, production deployment, catalog management, historical snapshots, finalized payroll, statutory rules, proration and bonus features remain outside scope. Employee endpoints serve the local demo without authorization; deployment requires an explicit access-control decision.
