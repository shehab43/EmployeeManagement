# Local setup and demo

Run PowerShell commands from the repository root unless indicated otherwise. Use fictional data in a development database.

## Prerequisites

- .NET 10 SDK/runtime support (`net10.0`); verification used SDK 11.0.101 with .NET/ASP.NET Core 10.0.16 runtimes.
- SQL Server reachable as `localhost`, integrated authentication, and permission to create a database. Verification used SQL Server 17.0.1165.4 on Windows. SQLCMD is needed for the SQL probes.
- Node 24.22.2 and npm 12.2.3 were verified. Angular/CLI 22.3 and TypeScript 6 dependencies are locked in package-lock.json.
- EF CLI 10.0.7, matching the EF packages. Install outside tracked source, or reuse an existing matching installation:

```powershell
dotnet tool install dotnet-ef --version 10.0.7 --tool-path "$env:TEMP/employee-payroll-ef"
dotnet restore BackEnd/EmployeeManagement.sln
dotnet build BackEnd/EmployeeManagement.sln --no-restore
```

## Configure and migrate

Set configuration in the current shell before EF or the API. Confirm the new database name is absent before first migration. Override the checked-in connection/JWT template placeholders; never commit local secrets.

```powershell
$demoDatabase = 'EmployeePayroll_Demo_' + [guid]::NewGuid().ToString('N')
sqlcmd -S localhost -E -C -Q "SELECT DB_ID(N'$demoDatabase') AS ExistingDatabase;"
# Continue only when ExistingDatabase is NULL. Keep this name for restarts.
$env:ConnectionStrings__DefaultConnection = "Server=localhost;Database=$demoDatabase;Integrated Security=True;TrustServerCertificate=True"
$env:Jwt__SecretKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(64))
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:Cors__AllowedOrigins__0 = 'http://localhost:4200'
& "$env:TEMP/employee-payroll-ef/dotnet-ef.exe" database update --project BackEnd/Infrastructure --startup-project BackEnd/Web.Api --no-build
& "$env:TEMP/employee-payroll-ef/dotnet-ef.exe" migrations list --project BackEnd/Infrastructure --startup-project BackEnd/Web.Api --no-build
& "$env:TEMP/employee-payroll-ef/dotnet-ef.exe" migrations has-pending-model-changes --project BackEnd/Infrastructure --startup-project BackEnd/Web.Api --no-build
```

Expect InitialEmployeeBrowse, EmployeeDepartments, EmployeePayComponents, and EmployeeAuthentication with no pending migrations/model changes. Stop on command failure. For an existing development database, retain its explicit connection/name, review/back up data, and apply only pending forward migrations. Never reset it or rewrite applied history. Department backfill retains employee values/audits, deleted rows and legacy names.

TrustServerCertificate is for local SQL development. Other environments need their certificate/connection policy. Process overrides disappear when the shell closes; .NET User Secrets is an alternative for persistent local configuration. Never print generated keys or commit local settings.

## Seed and run

```powershell
$env:Seed__Employees = 'true'
$env:Seed__Auth = 'true'
# Set Seed__OmarPassword and Seed__AlicePassword to private values in this shell or User Secrets.
dotnet run --project BackEnd/Web.Api --no-build --no-launch-profile --urls http://localhost:5100
```

Startup does **not** apply migrations. `Seed:Employees` opts into three fictional employees and the department seed. `Seed:Auth` runs only in Development when explicitly enabled, requires both private sample passwords, and provisions Omar as HR and Alice as Employee without replacing existing credentials or roles. The component migration seeds four read-only types. Stable IDs and retaining lookups preserve existing values/audits and soft-deleted rows without restoring deleted samples. Stop with Ctrl+C and restart the same command to check retention. Set Seed__Employees=false after initialization if sample initialization is no longer wanted. Catalogs have no write API or management UI.

In a second shell:

```powershell
Set-Location FrontEnd/EmployeeManagement
npm ci
npm start -- --host localhost --port 4200
```

Open `http://localhost:4200/login` and sign in as Omar for employee management or Alice for her own payslip. The checked-in proxy maps `/api/**` to `http://localhost:5100` and strips `/api`; the Angular service uses that prefix. For another API port, supply an external proxy configuration with a changed target using `--proxy-config <path>`. Recheck CORS for direct cross-origin calls. Employee routes render on the client; production SSR output requires an explicit API proxy/deployment configuration.

Development OpenAPI: `http://localhost:5100/swagger/v1/swagger.json`; Swagger UI: `/swagger`. Money is a JSON decimal **string**, e.g. `"10000.00"`. Writes require payComponents (an empty array is valid). See feature docs for contracts/error codes and [payslip configuration](employee-payslip.md) for Payroll defaults/overrides. Validated Options reject invalid rules at startup; restart after changing rules. HTTP-only startup may log that an HTTPS redirect port is unavailable; use the HTTPS launch profile/certificate when HTTPS is required.

## Demo and verification

1. Browse/search employees and create a fictional Active employee with a catalog department and valid hire date.
2. Use base salary `10000.00`, Transport `1000.00`, Housing `500.00`, and Loan repayment `100.00`. Saved detail groups items and preserves exact strings.
3. Calculate the hire month with default rules: gross `11500.00`, tax `800.00`, insurance `500.00`, other deductions `100.00`, net `10100.00`.
4. Edit department/items/salary, save and recalculate the same month. Prehire months and currently Inactive status produce clear errors.
5. Delete the synthetic employee from the list. Normal detail/payslip return 404, its email stays reserved, and original samples/catalogs remain intact.

```powershell
dotnet test BackEnd/Unit.Tests/Unit.Tests.csproj --no-build
dotnet run --project BackEnd/Application.Tests/Application.Tests.csproj --no-build
Set-Location FrontEnd/EmployeeManagement
npm test -- --watch=false
npm run build
```

Default executable regressions use isolated SQLite/ephemeral loopback HTTP. Core xUnit tests need no real database/network. Historical opt-in SQL runners deliberately guard the coordinator's named database; do not run them concurrently against it or reset it for an earlier schema. Fresh verification used external copies changing only guards/paths; see [verification](submission-verification.md). No database cleanup/drop is automatic.
