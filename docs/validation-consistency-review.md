# Backend validation and repository consistency review

This records the earlier refactoring. Its repository list-query and pagination placement was superseded by the approved Takwene pattern; see [current architecture](architecture.md) and the [list-query session record](../ai-usage/list-query-pattern-session.md).

Date: 2026-12-11 (Africa/Cairo). Base: integration/employee-payroll at db4606b. Refactoring and verification are complete locally; all changes remain uncommitted.

## Architectural reference

Inspected Takwene master at commit 25d748a9752b4c3ed5d194477ef3a1100eaea221 through read-only GitHub connector calls: Artist entity/errors, IArtistRepository, ArtistRepository, create command/validator/handler/controller, artist list handler, GenericRepository contracts/implementation, and ValidationBehavior. References: [Artist validator](https://github.com/shehab43/Takwene/blob/25d748a9752b4c3ed5d194477ef3a1100eaea221/Application/UseCases/Artists/Commands/CreateArtist/CreateArtistCommandValidator.cs), [repository](https://github.com/shehab43/Takwene/blob/25d748a9752b4c3ed5d194477ef3a1100eaea221/Infrastructure/Repositorys/ArtistRepository.cs), [pipeline](https://github.com/shehab43/Takwene/blob/25d748a9752b4c3ed5d194477ef3a1100eaea221/Application/Abstractions/Behaviors/ValidationBehavior.cs).

Used its operation-local AbstractValidator, Domain error definitions and entity-specific repository inheritance. Preserved this project's sequential validation, query filters, field metadata, database race protection and HTTP classifications instead of copying the reference's parallel validation or behavior blindly. No Takwene modification occurred. This supersedes the earlier missing User-request reference; User code remains unchanged.

## Inconsistencies resolved

- Create/update validators were duplicated bulk adapters over Domain validation, embedded in request files. They now use operation-local validator files, RuleFor, built-ins, MustAsync, explicit Domain messages/codes and shared child validators.
- Added null command-input guards. Basic field failures stop all database validation, without losing independent Domain guards.
- Moved email prechecks and initial catalog availability checks into validators. Update validators defer missing/deleted-target404 to the handler. Ordered dependent checks preserve basic400 -> target404 -> email409 -> catalog400.
- Removed the explicit repeated EmployeeValidation pass and inline email query from the update handler, and the email query from creation. Handlers retain execution, resource lookup, aggregate mutation and loaded-reference disappearance guards.
- ValidationBehavior previously converted every validator failure to400. Domain Error metadata through WithState now preserves explicitly declared classifications, including Employee.EmailNotUnique/409. Ordinary field failures still return ValidationError/400, with exact lower-camel/indexed paths. Validators remain sequential and cancellation-aware.
- Replaced all direct IGenericRepository parameters in Application use cases and the catalog helper. Moved email predicates, employee filtering/projection/pagination and catalog queries into entity repositories.
- Centralized reusable input/transport/paging errors in EmployeeErrors and PayslipErrors, retaining existing codes, descriptions and property paths. Pagination descriptions are characterized against the previous FluentValidation defaults.

## Complete validator and request inventory

| Validator | Role |
| --- | --- |
| CreateEmployeeCommandValidator | Basic child validation, null guard, repository email conflict, then catalog validation |
| UpdateEmployeeCommandValidator | Same input rules; missing target defers to handler before email/catalog checks; uniqueness excludes self |
| EmployeeInputValidator | Shared basic text/email/date/status/department/salary/item rules |
| EmployeePayComponentInputValidator | Nonempty type ID and non-negative decimal(18,2) amount |
| EmployeeReferencesValidator | MustAsync department existence, followed by one batch component-availability query with indexed failures |
| GetEmployeesQueryValidator | Page/range/offset validation, Domain codes/messages; colocated separate file |
| PayrollOptionsValidator | Unchanged IValidateOptions startup rules, moved to its own configuration file; validates nested TaxBracketOptions |

All eight production requests were reviewed: create/update/delete Employee, employee list/detail/payslip, departments and pay component types. No empty validators were added to parameterless catalogs. Guid-only operations retain binding400 and missing/deleted404. Payslip's typed DateOnly requires no invented day/future-month restriction: strict yyyy-MM parsing remains at the API boundary and current-state/hire-month eligibility stays in the handler with its approved409 outcomes. PayrollOptions keeps ADR-0003's required Options Pattern/startup validation rather than becoming a MediatR request validator.

## Repository inventory

Direct generic injection occurred in six production files: create/update/delete handlers, department query handler, component-type query handler, and EmployeeCatalogReferences (ten parameter positions). None remain in Application.

| Entity | Domain contract | Infrastructure implementation | Named queries |
| --- | --- | --- | --- |
| Employee | Existing IEmployeeRepository, extended | Existing EmployeeRepository, extended | New ExistsByEmailAsync (trim/case/self-exclusion), GetPageAsync; retained GetWithItemsAsync/GetWithItemsForUpdateAsync and tracked delete lookup |
| Department | New IDepartmentRepository | New DepartmentRepository | GetCatalogAsync; inherited DoesEntityExistAsync for request checks |
| PayComponentType | New IPayComponentTypeRepository | New PayComponentTypeRepository | GetAvailableByIdsAsync, GetCatalogAsync |
| EmployeePayComponent | New IEmployeePayComponentRepository | New EmployeePayComponentRepository | Inherited CRUD only, used within employee command orchestration |
| User | Existing IUserRepository | Existing UserRepository | Already compliant; unchanged |

Interfaces inherit IGenericRepository; implementations inherit GenericRepository. No CRUD copies or trivial forwarding methods were added. All dedicated repositories are scoped and share the existing context/transaction boundary. No new SaveChanges, Unit of Work or independent child mutation route/service was introduced. Generic infrastructure registration is retained for infrastructure/existing regressions; application use cases consume entity interfaces.

EmployeeRepository reuses the existing injected IPaginationService, preserving SQL filtering, projection, stable Id ordering, pagination, cancellation and no-tracking reads. PageinatedList's existing shape and EmployeeSummary's existing projection moved inward to Domain so Domain repository contracts do not reference Application. Their C# namespaces/locations changed; HTTP contracts and JSON shapes did not. There is no new paging abstraction or business entity.

## Preserved layer responsibilities and justified differences

- Domain validation independently protects controlled Employee.Create/Update and shares existing monetary/email predicates with request validators. Built-in email/length rules were not substituted where they would change accepted email syntax or trimming behavior.
- A batched CustomAsync check is used only to avoid per-item database reads while emitting all original indexed availability errors. Duplicate-item collection checks likewise preserve indexed codes. Other applicable scalar/database rules use RuleFor/built-ins/MustAsync.
- Execution reloads required catalog rows for response assembly; null/unavailable guards protect against changes after request validation. These checks use the necessary loaded data and avoid a new cross-pipeline cache abstraction.
- Database unique/check/FK constraints and SQL2601/2627 mapping are unchanged. Filtered prechecks do not reveal deleted records; the unfiltered employee email index still reserves deleted addresses.
- Soft-delete omissions are marked before the tracked aggregate removes them. A temporary reordering failed two original regressions through EF required-relationship handling; restoring the existing order fixed both, with assertions retained.
- API monetary/date/month parsing and sanitized model binding remain transport concerns; startup options validation remains configuration-specific. These differences are intentional, not competing request-validation pipelines.
- No Domain/EF boundary, User feature, payroll formula, BA-001–BA-008, ADR-0003, approved four-entity model, frontend source, package or migration was changed beyond the documented validation/repository refactor. No unresolved architectural inconsistency was identified in scope.

## Actual verification

| Check | Result |
| --- | --- |
| Backend solution build, no restore | PASS, 0 errors; existing CS8618 AutoMapperExtensions.Mapper warning |
| Isolated xUnit | PASS132/132, 0 skipped; 12 new convention cases plus2 domain null-input cases, original118 retained |
| Executable regressions | PASS56/56, with original assertions plus additional API precedence coverage |
| API contracts within regressions | PASS: catalogs, create/edit/delete/list/payslip, strict representations, indexed400 errors, 404/409 codes/precedence, schema monetary strings, rollback/current-data behavior |
| Explicit SQL Server component acceptance | PASS; exact money, named repository email/self-exclusion/filter/page queries, atomicity, conflicts, reserved deleted email, FKs/uniqueness/check constraints and seed retention; fixtures rolled back |
| EF model consistency | No pending model changes |
| Applied migrations | All three existing migrations applied; none pending |
| SQL original data inspection | Original3 employees, salary sum31000.50, zero original deletions/UpdatedOn values; catalogs3/4 |
| Static review | No Application generic repository injection/inline persistence predicates; User/frontend/constraints/migrations/packages unchanged; no new repository saves |

TDD: the conflict-classification test compiled and failed first (Validation.General instead of Employee.EmailNotUnique), then passed after the pipeline fix. Remaining edits preserve established behavior and were checked by existing regressions and added characterization/boundary tests. One test setup had an ambiguous target-typed-new compile error, corrected to an explicit request type; it is not claimed as behavioral red. Application checks ran after the last application source changes. Two domain null-input test cases were then added; the final dotnet test command rebuilt the affected projects and passed132/132. Frontend/browser checks were not rerun because no frontend source or HTTP shape changed.

## Delivery boundaries

At completion of implementation review, no Git staging/commit/push/merge/PR, issue mutation/closure, destructive database operation, secret persistence, PDF publication/attachment, or Takwene write had occurred. The user later approved the local commit, documented below. Instruction updates are in root AGENTS and BackEnd/AGENTS sections5/9. The [AI session record](../ai-usage/validation-consistency-session.md) retains the initial investigation and subsequent implementation evidence.

## Code review disposition — 2026-12-11

The user approved the review and explicitly deferred the proposed P2/P3 refactoring:

- Keep the update target-existence and email checks as implemented; defer any database round-trip optimization as a non-critical performance improvement. The required 404-before-409 precedence remains intact.
- Keep the deliberate duplication between Application request validation and independent Domain invariants. Both boundaries continue to protect the approved rules; no further abstraction or architectural refactor is authorized.
- Leave the pre-existing `CS8618` warning on `AutoMapperExtensions.Mapper` unchanged. It is outside this refactor; no warning suppression or mapper redesign was made.

No implementation changes were made in response to the review findings. The approved validation, repository, test, and documentation changes were committed locally with subject `refactor: standardize validation and entity-specific repositories`. No push, merge into develop/main, PR, or issue closure was performed. The confidential assessment PDF and secrets were not staged.

## Changed files

54 paths are listed below. The removed Application PageinatedList path is a relocation to Domain/Common, not a removed paging capability.

| Change | File |
| --- | --- |
| Modified | [AGENTS.md](../AGENTS.md) |
| Modified | [BackEnd/AGENTS.md](../BackEnd/AGENTS.md) |
| Modified | [BackEnd/Application.Tests/EmployeeCreateTests.cs](../BackEnd/Application.Tests/EmployeeCreateTests.cs) |
| Modified | [BackEnd/Application.Tests/EmployeeUpdateTests.cs](../BackEnd/Application.Tests/EmployeeUpdateTests.cs) |
| Modified | [BackEnd/Application/Abstractions/Behaviors/ValidationBehavior.cs](../BackEnd/Application/Abstractions/Behaviors/ValidationBehavior.cs) |
| Modified | [BackEnd/Application/Abstractions/Pageination/IPaginationService.cs](../BackEnd/Application/Abstractions/Pageination/IPaginationService.cs) |
| Relocated old path | BackEnd/Application/Abstractions/Pageination/PageinatedList.cs |
| Modified | [BackEnd/Application/UseCases/Departments/Queries/GetDepartments/GetDepartmentsQuery.cs](../BackEnd/Application/UseCases/Departments/Queries/GetDepartments/GetDepartmentsQuery.cs) |
| Modified | [BackEnd/Application/UseCases/Employees/Commands/CreateEmployee/CreateEmployeeCommand.cs](../BackEnd/Application/UseCases/Employees/Commands/CreateEmployee/CreateEmployeeCommand.cs) |
| Modified | [BackEnd/Application/UseCases/Employees/Commands/CreateEmployee/CreateEmployeeCommandHandler.cs](../BackEnd/Application/UseCases/Employees/Commands/CreateEmployee/CreateEmployeeCommandHandler.cs) |
| Modified | [BackEnd/Application/UseCases/Employees/Commands/DeleteEmployee/DeleteEmployeeCommandHandler.cs](../BackEnd/Application/UseCases/Employees/Commands/DeleteEmployee/DeleteEmployeeCommandHandler.cs) |
| Modified | [BackEnd/Application/UseCases/Employees/Commands/UpdateEmployee/UpdateEmployeeCommand.cs](../BackEnd/Application/UseCases/Employees/Commands/UpdateEmployee/UpdateEmployeeCommand.cs) |
| Modified | [BackEnd/Application/UseCases/Employees/Commands/UpdateEmployee/UpdateEmployeeCommandHandler.cs](../BackEnd/Application/UseCases/Employees/Commands/UpdateEmployee/UpdateEmployeeCommandHandler.cs) |
| Modified | [BackEnd/Application/UseCases/Employees/EmployeeCatalogReferences.cs](../BackEnd/Application/UseCases/Employees/EmployeeCatalogReferences.cs) |
| Modified | [BackEnd/Application/UseCases/Employees/Queries/GetEmployees/GetEmployeesQuery.cs](../BackEnd/Application/UseCases/Employees/Queries/GetEmployees/GetEmployeesQuery.cs) |
| Modified | [BackEnd/Application/UseCases/Employees/Queries/GetEmployees/GetEmployeesQueryHandler.cs](../BackEnd/Application/UseCases/Employees/Queries/GetEmployees/GetEmployeesQueryHandler.cs) |
| Modified | [BackEnd/Application/UseCases/Employees/Queries/GetPayComponentTypes/GetPayComponentTypesQuery.cs](../BackEnd/Application/UseCases/Employees/Queries/GetPayComponentTypes/GetPayComponentTypesQuery.cs) |
| Modified | [BackEnd/Domain/Abstractions/Contracts/IEmployeeRepository.cs](../BackEnd/Domain/Abstractions/Contracts/IEmployeeRepository.cs) |
| Modified | [BackEnd/Domain/Entities/Employees/EmployeeErrors.cs](../BackEnd/Domain/Entities/Employees/EmployeeErrors.cs) |
| Modified | [BackEnd/Domain/Entities/Employees/EmployeeValidation.cs](../BackEnd/Domain/Entities/Employees/EmployeeValidation.cs) |
| Modified | [BackEnd/Infrastructure/Database/PaginationService.cs](../BackEnd/Infrastructure/Database/PaginationService.cs) |
| Modified | [BackEnd/Infrastructure/DependencyInjection.cs](../BackEnd/Infrastructure/DependencyInjection.cs) |
| Modified | [BackEnd/Infrastructure/Repositorys/EmployeeRepository.cs](../BackEnd/Infrastructure/Repositorys/EmployeeRepository.cs) |
| Modified | [BackEnd/Unit.Tests/CreateEmployeeUseCaseTests.cs](../BackEnd/Unit.Tests/CreateEmployeeUseCaseTests.cs) |
| Modified | [BackEnd/Unit.Tests/DeleteEmployeeUseCaseTests.cs](../BackEnd/Unit.Tests/DeleteEmployeeUseCaseTests.cs) |
| Modified | [BackEnd/Unit.Tests/EmployeeCatalogReferenceTests.cs](../BackEnd/Unit.Tests/EmployeeCatalogReferenceTests.cs) |
| Modified | [BackEnd/Unit.Tests/EmployeeCreationTests.cs](../BackEnd/Unit.Tests/EmployeeCreationTests.cs) |
| Modified | [BackEnd/Unit.Tests/EmployeeListQueryTests.cs](../BackEnd/Unit.Tests/EmployeeListQueryTests.cs) |
| Modified | [BackEnd/Unit.Tests/EmployeePayslipTests.cs](../BackEnd/Unit.Tests/EmployeePayslipTests.cs) |
| Modified | [BackEnd/Unit.Tests/UpdateEmployeeUseCaseTests.cs](../BackEnd/Unit.Tests/UpdateEmployeeUseCaseTests.cs) |
| Modified | [BackEnd/Web.Api/Configuration/PayrollOptions.cs](../BackEnd/Web.Api/Configuration/PayrollOptions.cs) |
| Modified | [BackEnd/Web.Api/Contracts/Employees/EmployeePageResponse.cs](../BackEnd/Web.Api/Contracts/Employees/EmployeePageResponse.cs) |
| Modified | [BackEnd/Web.Api/Contracts/Employees/EmployeePayslipRequest.cs](../BackEnd/Web.Api/Contracts/Employees/EmployeePayslipRequest.cs) |
| Modified | [BackEnd/Web.Api/Contracts/Employees/EmployeeWriteRequest.cs](../BackEnd/Web.Api/Contracts/Employees/EmployeeWriteRequest.cs) |
| Modified | [docs/architecture.md](../docs/architecture.md) |
| Created | [BackEnd/Application/UseCases/Employees/Commands/CreateEmployee/CreateEmployeeCommandValidator.cs](../BackEnd/Application/UseCases/Employees/Commands/CreateEmployee/CreateEmployeeCommandValidator.cs) |
| Created | [BackEnd/Application/UseCases/Employees/Commands/UpdateEmployee/UpdateEmployeeCommandValidator.cs](../BackEnd/Application/UseCases/Employees/Commands/UpdateEmployee/UpdateEmployeeCommandValidator.cs) |
| Created | [BackEnd/Application/UseCases/Employees/EmployeeInputValidator.cs](../BackEnd/Application/UseCases/Employees/EmployeeInputValidator.cs) |
| Created | [BackEnd/Application/UseCases/Employees/EmployeePayComponentInputValidator.cs](../BackEnd/Application/UseCases/Employees/EmployeePayComponentInputValidator.cs) |
| Created | [BackEnd/Application/UseCases/Employees/EmployeeReferencesValidator.cs](../BackEnd/Application/UseCases/Employees/EmployeeReferencesValidator.cs) |
| Created | [BackEnd/Application/UseCases/Employees/Queries/GetEmployees/GetEmployeesQueryValidator.cs](../BackEnd/Application/UseCases/Employees/Queries/GetEmployees/GetEmployeesQueryValidator.cs) |
| Created | [BackEnd/Domain/Abstractions/Contracts/IDepartmentRepository.cs](../BackEnd/Domain/Abstractions/Contracts/IDepartmentRepository.cs) |
| Created | [BackEnd/Domain/Abstractions/Contracts/IEmployeePayComponentRepository.cs](../BackEnd/Domain/Abstractions/Contracts/IEmployeePayComponentRepository.cs) |
| Created | [BackEnd/Domain/Abstractions/Contracts/IPayComponentTypeRepository.cs](../BackEnd/Domain/Abstractions/Contracts/IPayComponentTypeRepository.cs) |
| Created | [BackEnd/Domain/Common/PageinatedList.cs](../BackEnd/Domain/Common/PageinatedList.cs) |
| Created | [BackEnd/Domain/Entities/Employees/EmployeeSummary.cs](../BackEnd/Domain/Entities/Employees/EmployeeSummary.cs) |
| Created | [BackEnd/Domain/Payroll/PayslipErrors.cs](../BackEnd/Domain/Payroll/PayslipErrors.cs) |
| Created | [BackEnd/Infrastructure/Repositorys/DepartmentRepository.cs](../BackEnd/Infrastructure/Repositorys/DepartmentRepository.cs) |
| Created | [BackEnd/Infrastructure/Repositorys/EmployeePayComponentRepository.cs](../BackEnd/Infrastructure/Repositorys/EmployeePayComponentRepository.cs) |
| Created | [BackEnd/Infrastructure/Repositorys/PayComponentTypeRepository.cs](../BackEnd/Infrastructure/Repositorys/PayComponentTypeRepository.cs) |
| Created | [BackEnd/Unit.Tests/ValidationConventionTests.cs](../BackEnd/Unit.Tests/ValidationConventionTests.cs) |
| Created | [BackEnd/Web.Api/Configuration/PayrollOptionsValidator.cs](../BackEnd/Web.Api/Configuration/PayrollOptionsValidator.cs) |
| Created | [ai-usage/validation-consistency-session.md](../ai-usage/validation-consistency-session.md) |
| Created | [docs/validation-consistency-review.md](../docs/validation-consistency-review.md) |
