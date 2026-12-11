\# Backend AGENTS.md



\## 1. Scope



These instructions apply to all backend code under `BackEnd/`.



Follow the repository-level `AGENTS.md` in addition to these backend-specific instructions.



\## 2. Technology Stack



\- .NET 10

\- ASP.NET Core Web API

\- Entity Framework Core

\- SQL Server

\- MediatR

\- FluentValidation

\- Clean Architecture

\- CQRS

\- Repository Pattern

\- Result Pattern

\- Dependency Injection



Inspect the existing project files before introducing or changing dependencies.



\## 3. Clean Architecture



Maintain the following project dependencies:



\- Domain: no project dependencies.

\- Application: depends on Domain.

\- Infrastructure: depends on Application and Domain as required.

\- Web.Api: depends on Application and Infrastructure.



Dependencies must point inward.



\### Domain Layer



Responsible for:



\- Entities and value objects.

\- Domain business rules and invariants.

\- Domain errors.

\- Result abstractions.

\- Existing repository contracts.

\- Framework-independent business calculations.



Rules:



\- No EF Core dependencies.

\- No ASP.NET Core dependencies.

\- No HTTP-specific logic.

\- No infrastructure implementations.

\- Protect entity invariants through controlled creation and modification where appropriate.

\- Avoid unnecessary domain abstractions.



\### Application Layer



Responsible for:



\- Commands and Queries.

\- Command and Query Handlers.

\- Use-case orchestration.

\- DTOs and response models.

\- FluentValidation validators.

\- MediatR pipeline behaviors.

\- Persistence and external service abstractions.



Rules:



\- Use EF Core async query execution only for the approved list-query pattern in section 5; keep DbContext and persistence implementations in Infrastructure.

\- Do not depend on DbContext.

\- Do not depend on Infrastructure.

\- Do not use HTTP-specific response types.

\- Use constructor dependency injection.

\- Keep handlers focused on individual use cases.

\- Delegate reusable business calculations to appropriate domain components.



\### Infrastructure Layer



Responsible for:



\- Entity Framework Core.

\- Database access and configuration.

\- Repository implementations.

\- Transaction management.

\- Persistence and repository query execution.

\- Database migrations.

\- Authentication implementations.

\- External service implementations.



Rules:



\- Keep EF Core persistence APIs inside Infrastructure; Application list queries follow section 5.

\- Implement the abstractions defined in the inner layers.

\- Use the existing ApplicationDbContext.

\- Use Fluent API for entity configurations.

\- Do not place business use cases inside repositories.



\### Web.Api Layer



Responsible for:



\- Controllers and HTTP endpoints.

\- Request binding.

\- HTTP response mapping.

\- Authentication and authorization.

\- Middleware configuration.

\- Dependency injection composition.

\- OpenAPI documentation.

\- Global exception handling.



Rules:



\- Keep controllers thin.

\- Delegate use cases to MediatR.

\- Do not access DbContext directly from controllers.

\- Do not implement business logic in controllers.

\- Use appropriate HTTP status codes.

\- Use the existing unified ProblemDetails mechanism.



\## 4. CQRS and MediatR



\- Separate write operations into Commands.

\- Separate read operations into Queries.

\- Each request must have a focused handler.

\- Commands may modify application state.

\- Queries must not modify application state.

\- Follow existing CQRS contracts and conventions.

\- Use explicit command and query contracts where available.

\- Do not depend on request class names for critical behavior when explicit contracts are available.

\- Do not introduce separate read and write databases unless explicitly required.



Organize use cases by feature and operation.



Example:



&#x20;   Application/

&#x20;     UseCases/

&#x20;       Employees/

&#x20;         Commands/

&#x20;           CreateEmployee/

&#x20;           UpdateEmployee/

&#x20;           DeleteEmployee/

&#x20;         Queries/

&#x20;           GetEmployees/

&#x20;           GetEmployeeById/



Keep requests, handlers, validators, and operation-specific response models close together.



## 5. Repository and IQueryable Rules



\- Preserve the existing Generic Repository approach.

\- Introduce feature-specific repositories when required.

\- Repository abstractions must remain independent of EF Core.

\- IQueryable is allowed for query composition.

\- Use LINQ for filtering, sorting, and projection.

\- Execute list queries asynchronously in Application using the approved Takwene pattern below. Other EF operations remain in Infrastructure.

\- Do not materialize entire database tables before filtering or pagination.

\- Avoid unnecessary database round trips.

\- Avoid N+1 queries.

\- Propagate CancellationToken through asynchronous operations.

\- Do not expose IQueryable directly through HTTP endpoints.



Do not introduce a new query abstraction if the existing implementation already satisfies the requirement.

### Mandatory entity repositories

- Application handlers, validators and feature services inject entity-specific interfaces, never `IGenericRepository<TEntity>` directly.
- Put contracts in `Domain/Abstractions/Contracts`: IEmployeeRepository, IDepartmentRepository, IPayComponentTypeRepository and IEmployeePayComponentRepository. Apply the same convention to other persisted entities; Employee is the sole authentication identity.
- Each interface inherits the existing generic repository interface; each Infrastructure implementation inherits GenericRepository<TEntity>. Reuse inherited CRUD without copying it or adding trivial forwarding methods.
- Add named entity queries for email uniqueness, catalog-reference validation and employee payroll inputs. Start entity-specific queries from inherited GetAll()/GetAll(predicate), composing includes and tracking as needed.
- Register each implementation scoped with the existing ApplicationDbContext. Repositories use the existing transaction boundary and never independently save or commit.
- EmployeePayComponent remains part of Employee's aggregate. Its repository serves employee command orchestration; expose no separate child mutation API/service that bypasses Employee invariants. Keep read-only catalogs read-only.

### List queries (approved Takwene pattern)

- Inject the entity-specific repository into each list handler and start with inherited GetAll()/GetAll(predicate). Compose use-case filtering, searching and deterministic ordering in the handler, then use the existing Project<TResponse>() AutoMapper extension.
- Pass the projected IQueryable to Application's PageinatedList<TResponse>.CreateAsync for paginated endpoints. This is the single implementation of count/skip/take; preserve sequential async execution and cancellation. Non-paginated lists materialize the projected query asynchronously without adding pagination.
- Keep response DTOs and projection profiles in Application, SQL query roots and persistence in Infrastructure, and repository contracts in Domain. Application may use EF async query extensions for this pattern but never DbContext. Preserve inherited no-tracking queries and global soft-delete filters.
- Configure mappings through the existing assembly scan and initialize AutoMapperExtensions.Mapper in the host bootstrap. Repository list/projection methods and a separate pagination service are unnecessary for this pattern.



\## 6. Entity Tracking



\- Use AsNoTracking for read-only operations.

\- Use tracked entities for update and delete operations.

\- Retrieve entities using the existing tracked retrieval methods when modifications are required.

\- Do not modify detached entities and assume that EF Core will persist the changes.

\- Avoid unnecessary Attach, Update, or reflection-based property modifications.

\- Avoid marking unrelated properties as modified.



\## 7. Transaction Management



The existing ITransactionManager is the single abstraction responsible for persistence coordination and transaction management.



Rules:



\- Keep ITransactionManager inside Application.

\- Keep its implementation inside Infrastructure.

\- Do not reintroduce IUnitOfWork.

\- Repositories must not independently commit transactions.

\- Avoid duplicated SaveChangesAsync calls.

\- Preserve the existing command persistence boundary.

\- Queries must not open write transactions or persist changes.

\- Successful Commands persist changes at the designated transaction boundary.

\- Failed Results must not persist unintended changes.

\- Unexpected exceptions must trigger rollback when appropriate.

\- Do not swallow exceptions.

\- Avoid unnecessary nested transactions.

\- Ensure repositories and transaction services share the same scoped ApplicationDbContext.



\## 8. Soft Delete and Auditing



\- Preserve the existing centralized Soft Delete implementation.

\- Keep Soft Delete processing inside Infrastructure.

\- Use the established DbContext persistence workflow.

\- Apply consistent global query filters to applicable entities.

\- Exclude deleted entities from normal queries and existence checks.

\- Do not physically delete soft-deletable entities through normal repository operations.

\- Do not bypass query filters without an explicitly approved use case.

\- Maintain creation, modification, and deletion audit fields consistently.

\- Use UTC timestamps for audit information.

\- Do not invent an authenticated user identity when none is available.



## 9. Validation

Use the Takwene Artist structure as the reference, adapted to this repository's approved behavior. Before editing, inspect `CreateEmployeeCommandValidator`, its Domain errors, entity repository and the existing `ValidationBehavior`.

- Put `<RequestName>Validator : AbstractValidator<TRequest>` in its own file beside the request/handler. Compose shared input/item validators rather than repeating adapters over an entire Domain validation result.
- Use `RuleFor`, built-in validators where compatible with existing semantics, explicit `WithMessage(error.Description)` and `WithErrorCode(error.Code)`. Keep reusable errors in the corresponding Domain error class. Reuse framework-independent precision/email predicates where built-ins would change accepted inputs.
- Inject entity-specific repository interfaces for database-dependent request validation; use `MustAsync` and propagate cancellation. A bulk `CustomAsync` check is appropriate when it avoids per-item database queries and must emit multiple indexed errors.
- Register through the existing Application assembly scan and execute through MediatR `ValidationBehavior`, before the command transaction pipeline. Handlers assume this request boundary; tests of request validation must exercise it.

Mandatory safeguards:

1. Execute validators and their scoped database operations sequentially. Use the existing sequential pipeline, not `Task.WhenAll` over a shared DbContext.
2. Use `CascadeMode.Stop`, dependent rules or conditional validation to skip database reads when basic input fails. Preserve precedence: basic400, then an update's missing-target404, then email409, then catalog400.
3. Retain database unique/check/FK constraints and centralized race-condition mapping. Prechecks never replace database integrity.
4. Preserve Domain error classification and HTTP400/404/409 behavior. For a non-validation failure emitted from a validator, supply its Domain Error through `WithState`; the existing pipeline preserves that classification. Resource-not-found handling, authorization and payroll eligibility stay in their appropriate use-case/business layer.
5. Preserve lower-camel property names, nested paths such as `payComponents[1].amount`, error codes and descriptions. Use property overrides; test both validator and API errors.

Keep independent Domain creation/update invariants. Avoid repeating the same request-validation pass inside handlers. Catalog rows loaded for execution still require disappearance/race guards; keep those checks with the loaded data. API string/date/month parsing belongs in transport mapping, not financial services. Payroll configuration keeps ADR-0003's Options Pattern, `IValidateOptions` and startup validation. Add request validators only for actual request rules: parameterless catalog queries need none, and a new identifier rejection must not silently replace an established404 with400.



\## 10. Error Handling



Preserve the existing Result Pattern and unified ProblemDetails architecture.



\- Use Result or Result<T> for expected business failures.

\- Use exceptions for unexpected failures.

\- Do not use exceptions for ordinary business control flow.

\- Do not scatter try/catch blocks throughout handlers.

\- Preserve centralized exception handling.

\- Keep HTTP error mapping inside Web.Api.

\- Do not duplicate ProblemDetails mapping implementations.

\- Preserve meaningful error codes.

\- Preserve field-level validation information.

\- Never expose sensitive implementation details to API consumers.



HTTP status conventions:



\- 400: Validation failure.

\- 401: Unauthorized.

\- 403: Forbidden.

\- 404: Resource not found.

\- 409: Business or data conflict.

\- 500: Unexpected internal failure.



\## 11. Database Design



\- Use meaningful entity and property names.

\- Configure relationships, constraints, and indexes explicitly where required.

\- Use database-level unique constraints for unique business values.

\- Configure monetary precision explicitly.

\- Avoid unnecessary eager loading.

\- Use deterministic ordering for paginated queries.

\- Validate pagination parameters and enforce reasonable page-size limits.

\- Create migrations for schema changes.

\- Do not execute destructive database operations without approval.

\- Do not modify previously applied migrations without approval.



\## 12. Payroll and Financial Logic



\- Use decimal for monetary amounts, tax rates, and financial calculations.

\- Never use float or double for payroll calculations.

\- Keep payroll calculation logic independent of EF Core and HTTP.

\- Keep tax brackets, insurance rates, and insurance caps configurable.

\- Do not hard-code configurable financial rules.

\- Apply progressive tax calculations correctly.

\- Make rounding explicit and document the chosen rounding policy.

\- Handle financial boundary conditions explicitly.

\- Do not invent payroll rules or assumptions without documenting and obtaining approval for them.

\- Keep financial calculations deterministic and independently testable.



\## 13. Dependency Injection



\- Use constructor injection.

\- Register dependencies in the appropriate composition methods.

\- Use scoped lifetimes for DbContext and persistence services.

\- Do not inject scoped dependencies into singleton services.

\- Do not call BuildServiceProvider during service registration.

\- Avoid Service Locator patterns.

\- Avoid static mutable dependencies.

\- Use AutoMapper through dependency injection if required.

\- Prefer simple manual mapping when sufficient.



\## 14. Asynchronous Programming



\- Use async/await for database and I/O operations.

\- Propagate CancellationToken.

\- Avoid async void.

\- Avoid blocking asynchronous operations using .Result or .Wait().

\- Do not use Task.Run for ordinary database operations.

\- Do not execute concurrent operations against the same DbContext instance.

\- Avoid unnecessary async wrappers.



\## 15. Security



\- Never hard-code or commit secrets.

\- Use environment variables or .NET User Secrets.

\- Validate security-sensitive configuration.

\- Disable sensitive database logging by default.

\- Never expose password hashes through API responses.

\- Enforce authorization on the server.

\- Do not trust identifiers or permissions supplied by clients.

\- Avoid logging sensitive employee and payroll data.

\- Use secure password hashing and token validation mechanisms.

\- Do not implement optional authentication features until the required scope is satisfied or explicitly approved.



\## 16. Coding Standards



\- Follow standard C# naming conventions.

\- Use PascalCase for types and public members.

\- Use camelCase for local variables and parameters.

\- Use clear, correctly spelled names.

\- Enable and respect nullable reference types.

\- Avoid unnecessary null-forgiving operators.

\- Prefer strongly typed contracts over magic strings.

\- Keep classes and methods focused.

\- Remove unused imports and dead code.

\- Avoid unnecessary comments.

\- Do not introduce unnecessary design patterns.



\## 17. Testing



Use the existing backend test infrastructure.



\- Add unit tests for domain rules and payroll calculations.

\- Add unit tests for employee validation.

\- Test boundary conditions and failure scenarios.

\- Keep unit tests independent of real databases and network services.

\- Use appropriate integration tests for persistence, tracking, transaction, and database-specific behavior when necessary.

\- Do not replace meaningful tests with weaker assertions.

\- Preserve existing regression tests.

\- Inspect the existing test runner before introducing new test dependencies.

\- Execute the relevant tests after changes.



\## 18. Build and Verification



Build the backend solution from the repository root:



&#x20;   dotnet build BackEnd/EmployeeManagement.sln



Inspect the existing test projects and use the appropriate test execution command.



Before completing a task:



\- Verify the affected projects build successfully.

\- Execute relevant tests.

\- Check for architectural boundary violations.

\- Check for security issues.

\- Review the final diff.

\- Report any verification that could not be completed.



\## 19. Prohibited Actions



\- Keep Domain free of EF Core. Application's EF usage is limited to the approved list-query pattern in section 5.

\- Do not reintroduce IUnitOfWork.

\- Do not duplicate transaction management or SaveChanges responsibilities.

\- Do not bypass the existing Result Pattern.

\- Do not duplicate global error handling.

\- Do not introduce unnecessary external libraries.

\- Do not perform unrelated refactoring.

\- Do not introduce unnecessary architectural complexity.

\- Do not modify Frontend unless explicitly requested.

\- Do not commit or push changes without approval.



\## 20. Definition of Done



Backend work is complete when:



\- The requested requirements are implemented.

\- Clean Architecture boundaries are preserved.

\- CQRS responsibilities are respected.

\- Validation and error handling are correct.

\- Persistence and transaction behavior are correct.

\- Security requirements are satisfied.

\- Relevant tests pass.

\- The backend solution builds successfully.

\- Architectural decisions and limitations are documented.

