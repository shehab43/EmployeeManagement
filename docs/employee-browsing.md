# Employee browsing (issue #1)

This slice provides `GET /employees`, the lazy `/employees` Angular route, and an opt-in fictional sample seed. Creation, editing, deletion, item catalogs, and payslips belong to later tickets. Its initial migration introduces only Employee and the pre-existing User model; there were no earlier migrations to extend when #1 was implemented.

**Redesign checkpoint:** this page documents the original #1 contract, including its free-text Department. The approved target uses DepartmentId and departmentName, as specified in [the revised specification](implementation-specification.md). Local adaptation is now authorized; this page must be updated with its actual results. Preserve the initial migration and existing data, using the forward migration/backfill in [the impact review](domain-redesign-impact.md).

## Run locally

Prerequisites: .NET 10-compatible SDK/runtime, SQL Server, Node/npm compatible with the checked-in Angular 22 project, and EF CLI 10.0.7 (`dotnet tool install --global dotnet-ef --version 10.0.7` if absent).

Use a **new disposable database name** for initial setup. Never apply this initial migration over an existing template/user database containing tables. In PowerShell at the repository root:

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

`Seed:Employees` is off unless explicitly enabled. The seed adds Alice Morgan, Omar Hassan, and Maya Patel with stable IDs and illustrative salaries. It does not overwrite rows with matching IDs/emails. A narrow seed-only unfiltered existence check prevents deleted samples from being recreated or their reserved email reused; normal list queries retain the centralized soft-delete filter. Remove `Seed__Employees` after setup. This seed is intended for serial local startup, not concurrent production bootstrapping. Startup does not automatically migrate a database.

## API contract

`GET /employees?pageNumber=1&pageSize=20&search=alice`

- Defaults: page 1, size 20. Page number must be positive, size 1–100, and `(pageNumber - 1) * pageSize` must fit an Int32 offset.
- Search trims surrounding whitespace, treats blank search as no filter, and matches a FullName substring case-insensitively. Filtering, ordering by Id, projection, and paging execute through the existing database pagination service. Reads are untracked and do not save or open write transactions.
- Response fields: `items`, `pageNumber`, `pageCount`, `hasPreviousPage`, `hasNextPage`. There is no `totalCount` or `pageSize` response field. No matches produce an empty items array and pageCount 0.
- Each item supplies `id`, `fullName`, `email`, `jobTitle`, `department`, `hireDate` (`yyyy-MM-dd`), `baseMonthlySalary`, and `status` (`Active`/`Inactive`). Audit/deletion fields are not exposed.
- `baseMonthlySalary` is an invariant **JSON string with exactly two decimal places**, for example `"10000.00"`. Application/Domain/EF values remain decimal. Angular retains and displays the string without Number/CurrencyPipe conversion. The OpenAPI schema describes the string contract at `/swagger/v1/swagger.json` in Development.
- Invalid pagination and malformed integer binding return the existing field-level `application/problem+json` response. Query validation codes are `Employees.PageNumber`, `Employees.PageSize`, and `Employees.PagingOffset`; binding uses `Request.Invalid`. Valid queries exclude soft-deleted employees.

SQL Server stores salary as decimal(18,2), HireDate as date, and Email with an unfiltered unique index under `Latin1_General_100_CI_AS`. Employee remains separate from User. Sensitive EF parameter logging is disabled.

## Checks

```powershell
dotnet build BackEnd/EmployeeManagement.sln
dotnet test BackEnd/Unit.Tests/Unit.Tests.csproj
dotnet run --project BackEnd/Application.Tests/Application.Tests.csproj
cd FrontEnd/EmployeeManagement
npm test -- --watch=false
npm run build
```

The xUnit project contains isolated list-query/validation tests. The existing executable retains all original regressions and adds monetary transport, repeatable seed, SQLite relational list, and real HTTP/OpenAPI checks. SQLite checks do not prove SQL Server collation/index behavior. UI tests exercise visible loading, required fields, exact money, navigation/search, focus restoration, empty results, and failure/retry. Final integrated SQL Server/browser/AXE acceptance is owned by the coordinating agent; it was not performed in this ticket worktree. See the [ticket AI/TDD record](../ai-usage/implementation-ticket-1.md) for actual evidence and limitations.
