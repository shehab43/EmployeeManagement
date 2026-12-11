# Employee browsing (issue #1)

This slice provides `GET /employees`, the lazy `/employees` Angular route, required department membership, and an opt-in fictional employee seed. Issue #2 adds [creation, current detail, catalogs, and pay components](employee-creation.md), preserving this browsing behavior. Editing, deletion, and payslips remain later tickets. The pre-existing User remains an access identity.

The approved [specification](implementation-specification.md) and [ADR-0003](adr/0003-unified-pay-components-and-departments.md) are implemented for #1. `InitialEmployeeBrowse` is unchanged. Forward migration `20261210174816_EmployeeDepartments` maps retained department names, including deleted employees, before enforcing required DepartmentId and its restricted FK. Only then does it remove the superseded free-text column. There is one list contract, without compatibility payloads.

## Run locally

Prerequisites: .NET 10-compatible SDK/runtime, SQL Server, Node/npm compatible with the checked-in Angular 22 project, and EF CLI 10.0.7 (`dotnet tool install --global dotnet-ef --version 10.0.7` if absent).

For first setup use a **new disposable database name**; never apply the initial migration over unrelated existing tables. For an existing #1 database with InitialEmployeeBrowse applied, the same `database update` command applies only the forward migration. Never reset/drop the database, delete migration history, or rewrite the initial migration. In PowerShell at the repository root:

```powershell
$env:ConnectionStrings__DefaultConnection = 'Server=localhost;Database=EmployeeManagement_Dev;Integrated Security=True;TrustServerCertificate=True'
dotnet ef database update --project BackEnd/Infrastructure --startup-project BackEnd/Infrastructure
$env:Jwt__SecretKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:Seed__Employees = 'true'
dotnet run --project BackEnd/Web.Api --no-launch-profile --urls http://localhost:5100
```

The process-local signing key satisfies the existing authentication configuration; this ticket adds no authentication flow. Keep secrets in environment variables/User Secrets. Do not save a generated key in tracked configuration.

In a second terminal:

```powershell
cd FrontEnd/EmployeeManagement
npm ci
npm start
```

Open `http://localhost:4200/employees`. The development proxy forwards `/api/employees` to `http://localhost:5100/employees`, avoiding a CORS change. Production hosting must provide an equivalent same-origin reverse proxy, or override the `EMPLOYEE_API_URL` injection token with the configured API URL and configure the API's existing allowed origins. Employee data is client rendered and excluded from build-time prerendering.

The forward migration seeds Engineering, Finance, and People with IDs `20000000-0000-0000-0000-000000000001` through `...0003`. Other retained legacy names receive deterministic IDs from the first 16 bytes of SHA-256 of their SQL Unicode names. Case-equivalent legacy names share one entry under Latin1_General_100_CI_AS; a binary-minimum spelling is chosen deterministically for custom names. Empty legacy names are retained rather than assigned an invented department. Employee IDs, salary, status, hire date, deletion state, and audit columns are untouched by the backfill.

`Seed:Employees` is off unless explicitly enabled. It ensures those departments and adds Alice Morgan, Omar Hassan, and Maya Patel with stable IDs and illustrative salaries. Department checks reuse an existing ID first, then a matching name; employee checks reuse ID/email. Narrow seed-only unfiltered checks include deleted rows, so reruns never overwrite/restore retained or deleted samples or change their audits. Normal queries retain centralized soft-delete filters. Remove `Seed__Employees` after setup. Seeding is intended for serial local startup, not concurrent production bootstrapping. Startup does not automatically migrate a database.

## API contract

`GET /employees?pageNumber=1&pageSize=20&search=alice`

- Defaults: page 1, size 20. Page number must be positive, size 1–100, and `(pageNumber - 1) * pageSize` must fit an Int32 offset.
- Search trims surrounding whitespace, treats blank search as no filter, and matches a FullName substring case-insensitively. Filtering, ordering by Id, projection, and paging execute through the existing database pagination service. Reads are untracked and do not save or open write transactions.
- Response fields: `items`, `pageNumber`, `pageCount`, `hasPreviousPage`, `hasNextPage`. There is no `totalCount` or `pageSize` response field. No matches produce an empty items array and pageCount 0.
- Each item supplies `id`, `fullName`, `email`, `jobTitle`, `departmentId` (GUID), `departmentName`, `hireDate` (`yyyy-MM-dd`), `baseMonthlySalary`, and `status` (`Active`/`Inactive`). Audit/deletion fields are not exposed.
- `baseMonthlySalary` is an invariant **JSON string with exactly two decimal places**, for example `"10000.00"`. Application/Domain/EF values remain decimal. Angular retains and displays the string without Number/CurrencyPipe conversion. The OpenAPI schema describes the string contract at `/swagger/v1/swagger.json` in Development.
- Invalid pagination and malformed integer binding return the existing field-level `application/problem+json` response. Query validation codes are `Employees.PageNumber`, `Employees.PageSize`, and `Employees.PagingOffset`; binding uses `Request.Invalid`. Valid queries exclude soft-deleted employees.

SQL Server stores salary as decimal(18,2), HireDate as date, and Email with an unfiltered unique index under `Latin1_General_100_CI_AS`. Department Name has a case-insensitive unique index; required Employee.DepartmentId has an indexed, non-cascading FK. Names are projected through the relationship in SQL without loading component collections. Employee remains separate from User. Sensitive EF parameter logging is disabled.

## Checks

```powershell
dotnet build BackEnd/EmployeeManagement.sln
dotnet test BackEnd/Unit.Tests/Unit.Tests.csproj
dotnet run --project BackEnd/Application.Tests/Application.Tests.csproj
cd FrontEnd/EmployeeManagement
npm test -- --watch=false
npm run build
```

Actual results: xUnit 12/12; executable regressions 47/47; Angular tests 5/5; backend and Angular builds pass. EF reports no pending model changes or migrations. Tests retain money, search, paging, validation, read-only behavior, loading, empty, failure/retry, and focus regressions, with department projection/FK and seed retention coverage added.

On the assigned `EmployeePayroll_Acceptance_20261210_1a2604f` database, the upgrade regression ran inside a rollback transaction before the actual forward migration. It compared every retained employee field/audit and included custom, case-equivalent deleted, and empty legacy department fixtures. The actual forward upgrade retained three employees and their department meanings. SQL Server checks reject missing/null membership, destructive department cascade deletion, and case-equivalent catalog duplicates. Repeated seeding preserves values/audits, including a temporarily modified/deleted employee; all probes roll back. No database was reset or dropped.

The assigned SQL seed integration check is opt-in and separate from default regressions:

```powershell
# Explicitly set the assigned connection before this check.
dotnet run --project BackEnd/Application.Tests -- --sql-department-acceptance
sqlcmd -S localhost -d EmployeePayroll_Acceptance_20261210_1a2604f -E -C -b -i BackEnd/Application.Tests/Sql/EmployeeDepartmentsConstraints.sql
```

The retained upgrade regression requires the assigned DB at InitialEmployeeBrowse, before upgrading; it refuses an already-upgraded schema. Generate an EF script from InitialEmployeeBrowse to EmployeeDepartments, then pass its path to `BackEnd/Application.Tests/Sql/Test-EmployeeDepartmentsUpgrade.ps1 -MigrationScript <path>`. It rolls back fixtures and schema changes. Do not reset the acceptance DB to rerun it.

SQL-backed API and browser smoke checks passed for revised departments, exact salary strings, trimmed uppercase search, empty results, and restored list. Real API checks also cover two-page navigation and field-level pagination errors. Browser AXE WCAG 2 A/AA and 2.1 AA scan of the seeded desktop list: zero violations, 24 passing checks, zero incomplete. This focused scan does not replace full manual accessibility assessment. The coordinator independently inspects #1 before releasing #2. See the [redesign AI/TDD record](../ai-usage/implementation-ticket-1-redesign.md) for evidence and limitations.
