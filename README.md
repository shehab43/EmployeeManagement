# Employee Management and Payroll Calculation

A backend API and Angular client for the Interface Full-Stack Code Assessment (2026).
The employee list, creation, current detail, read-only catalogs, atomic editing, soft deletion, and itemized monthly payslips are integrated. Start with [Getting Started](#getting-started) below. Further reading: [architecture and dependencies](docs/architecture.md), [verification and submission limitations](docs/submission-verification.md), and feature contracts for [browsing](docs/employee-browsing.md), [creation](docs/employee-creation.md), [editing](docs/employee-editing.md), [deletion](docs/employee-soft-delete.md), and [payslips/configuration](docs/employee-payslip.md).

## Getting Started

The commands below use **PowerShell**. Run backend commands from the repository root and use a second terminal for Angular. Development demo accounts, seeding and a temporary JWT signing key are configured automatically.

### 1. Prerequisites

- **.NET 10 SDK** and ASP.NET Core 10 runtime (`net10.0`). A newer SDK can also build the project when the .NET 10 runtime is installed; verification used SDK 11.0.101 with runtime 10.0.16.
- **Node.js 24**, version **24.15.0 or later**; verified with **24.22.2** and **npm 12.2.3** (the project's declared npm version).
- **Angular/CLI 22.3**, installed locally by `npm ci`; no global Angular CLI installation is needed.
- A running **SQL Server** instance, such as SQL Server Developer or Express, and a login permitted to create the demo database and apply migrations. The example uses Windows authentication against `localhost`; change the server name for a named instance or remote server.
- **Git**, PowerShell, a current browser, and internet access to restore NuGet/npm packages. EF CLI **10.0.7** is installed by the commands below, matching the project's EF packages.

### 2. Clone the Repository

```powershell
git clone https://github.com/shehab43/EmployeeManagement.git
cd EmployeeManagement
```

| Location | Contents |
|---|---|
| `BackEnd/EmployeeManagement.sln` | Backend solution: Domain, Application, Infrastructure, Web API and tests |
| `BackEnd/Web.Api/` | API host and configuration |
| `FrontEnd/EmployeeManagement/` | Angular application and development API proxy |
| `docs/` | Requirements, architecture, decisions and feature documentation |
| `ai-usage/` | AI assistance and verification records |

### 3. Database Setup

SQL Server must be running. The default connection in `BackEnd/Web.Api/appsettings.json` uses Windows authentication against `localhost`, database `EmployeeManagementDemo`. Change that connection if your SQL instance differs, then restore dependencies and apply migrations:

```powershell
dotnet restore BackEnd/EmployeeManagement.sln

$efTools = Join-Path ([IO.Path]::GetTempPath()) 'employee-management-ef-10.0.7'
dotnet tool install dotnet-ef --version 10.0.7 --tool-path "$efTools"
& "$efTools/dotnet-ef" database update --project BackEnd/Infrastructure --startup-project BackEnd/Web.Api
& "$efTools/dotnet-ef" migrations list --project BackEnd/Infrastructure --startup-project BackEnd/Web.Api
```

For SQL Express, replace `Server=localhost` with your instance, for example `Server=localhost\SQLEXPRESS`. For SQL authentication, supply a connection-string environment override with your login/password; keep actual SQL credentials outside source control. `TrustServerCertificate=True` is for this local Development setup. No authentication environment variables or User Secrets are required for the demo.

Migrations create the database/schema and four reusable pay component types. Expect four applied migrations, ending in `EmployeeAuthentication`. On the first API startup, the enabled seeds automatically add departments and three fictional employees, then hash and provision Omar's HR credentials and Alice's Employee credentials. Maya remains inactive without credentials. Rerunning seeds preserves existing records, passwords and roles. Startup does not apply migrations; run `database update` first. No database reset is needed.

Both base and Development settings target the dedicated `EmployeeManagementDemo` database. Environment variables or .NET User Secrets can override that target. To check the database EF will use, run:

```powershell
& "$efTools/dotnet-ef" dbcontext info --project BackEnd/Infrastructure --startup-project BackEnd/Web.Api
```

Alternatively, in Visual Studio's Package Manager Console, use the explicit projects and connection:

```powershell
Get-DbContext -Project Infrastructure -StartupProject Web.Api
Update-Database -Project Infrastructure -StartupProject Web.Api -Connection 'Server=localhost;Database=EmployeeManagementDemo;Integrated Security=True;TrustServerCertificate=True'
```

An existing `Users` table alongside unrelated migration IDs means the selected database belongs to another schema/version. Select a new dedicated database and apply the full chain; do not insert migration-history rows or delete individual tables to force it through.

### 4. Run the Backend

Trust the local HTTPS certificate once, then run the HTTPS launch profile:

```powershell
dotnet restore BackEnd/EmployeeManagement.sln
dotnet dev-certs https --trust
dotnet run --project BackEnd/Web.Api --launch-profile https
```

- API base URL: **https://localhost:7076** (for example, `POST /auth/login` and `GET /employees`). There is no backend `/api` prefix.
- Swagger UI: **https://localhost:7076/swagger**.
- OpenAPI document: **https://localhost:7076/swagger/v1/swagger.json**.

The HTTPS profile sets Development automatically and also listens on HTTP port 5079. In Visual Studio, select `Web.Api` as the startup project, choose the `https` profile and run. Both launch methods seed the demo accounts automatically. With no configured key, Development generates an in-memory JWT signing key per API process; restarting the API invalidates its previous tokens. Production requires an explicit key and receives neither this fallback nor the Development seed defaults.

### 5. Run the Frontend

Open a second terminal at the repository root:

```powershell
cd FrontEnd/EmployeeManagement
npm ci
npm start -- --host localhost --port 4200
```

Open **http://localhost:4200/login**. `proxy.conf.json` forwards `/api/**` to `https://localhost:7076` and removes `/api` before forwarding. No API URL change is required for these commands. If you change the backend port, update the proxy target and restart Angular. Its `secure: false` setting permits the local Development certificate.

### 6. Demo Login Credentials

**These are public, Development-only demonstration credentials**, predefined in `BackEnd/Web.Api/appsettings.Development.json`. Use them only with fictional evaluation data. Employee emails remain in `EmployeeSeed.cs`; passwords are hashed before database storage.

| Account | Email | Password | Access |
|---|---|---|---|
| HR | [omar.hassan@example.test](mailto:omar.hassan@example.test) | `Admin@12345` | Full employee management, catalog lookup and payroll functionality |
| Employee | [alice.morgan@example.test](mailto:alice.morgan@example.test) | `Employee@12345` | Own payslip only |

Employee and authentication seeding are enabled by default in Development; authentication seeding is rejected outside Development. Ordinary employee creation supplies no credentials. Tokens remain in browser memory and expire after 30 minutes by default; reloading the page requires login again. Existing seeded passwords are never overwritten, so these logins require a fresh database or accounts first provisioned with these values.

### 7. How to Test the Application

1. Sign in as **Omar**. The employee list opens. Search for `alice`, then clear the search to restore all employees.
2. Choose **Create employee**. Supply a unique email, department, job title, Active status and a hire date no later than today. Use base salary `10000.00`, Transport `1000.00`, Housing `500.00`, and Loan repayment `100.00`.
3. Open the new employee's **Payslip**, select the hire month and calculate. With default payroll rules, gross is `11500.00`, tax `800.00`, insurance `500.00`, other deductions `100.00`, and net `10100.00`. Payslips are calculated on demand and are not saved as historical records.
4. **Edit** the new employee's salary or components, save, and recalculate to see the current values. A pre-hire payroll month or an Inactive employee produces an eligibility error.
5. Check **Previous/Next** pagination. The UI uses 20 employees per page, so both buttons are initially disabled with only three samples; create enough fictional employees to enable Next. Search resets navigation to the first page.
6. **Delete** only your synthetic employee and confirm. The list refreshes; deleted records disappear from normal queries and their email remains reserved.
7. **Sign out**, then sign in as **Alice**. Her own payslip opens. Attempt `/employees` or another employee's payslip URL: the client restricts navigation. With Alice's bearer token, direct requests to `GET /employees` or another employee's payslip also return **403**, enforced by the backend. Missing/expired tokens return **401**.
8. **Sign out** and confirm protected routes require login again.

### 8. Run Automated Tests

From the repository root:

```powershell
dotnet test BackEnd/Unit.Tests/Unit.Tests.csproj
dotnet run --project BackEnd/Application.Tests
```

The second command runs the executable integration regression suite, including isolated SQLite databases and temporary local HTTP servers. These suites do not require your SQL Server demo database.

From `FrontEnd/EmployeeManagement`:

```powershell
npm test -- --watch=false
npm run build
```

Optional backend build: `dotnet build BackEnd/EmployeeManagement.sln`. The frontend tests use Vitest/jsdom; no browser-driver installation is required.

### 9. Troubleshooting

| Problem | What to check |
|---|---|
| SQL connection/login failure | Start SQL Server; check the instance name, authentication mode and database-creation permissions. LocalDB and Express may use different server names. |
| Missing tables, seed errors, or error 2714 (`Users` already exists) | Check `dbcontext info` and `migrations list`. Use a dedicated database, not the Takwene database or a schema created outside this migration chain. Run migrations before API startup, with the same connection override. Never fake migration-history entries. |
| EF tool already installed or not found | Reuse the existing `$efTools` directory; skip installation if it already contains version 10.0.7. Invoke the full tool path shown above, not a machine-specific global installation. |
| Port in use or Angular proxy failure | Free ports 7076/5079/4200, or choose alternatives and adjust the proxy target. Select the https launch profile so Angular reaches port 7076. |
| JWT configuration error or no demo accounts | Use the https launch profile (Development). Its defaults provide seed flags/passwords and a temporary signing key; check for old environment/User Secrets overrides. Production deliberately requires an explicit key. |
| Demo login fails after earlier experimentation | Seeds preserve existing hashes/roles and do not restore deleted or inactive samples. Use a new database name and repeat migration/startup instead of deleting existing data. |
| Login disappears on refresh/expiry | Expected: tokens are stored only in memory. Sign in again. For 403, use the account permitted to access the resource. |
| NuGet/npm installation fails | Check SDK/Node versions and network/proxy access. Run `npm ci` inside the frontend folder; do not regenerate the lockfile to bypass an installation error. |
| SDK/runtime or HTTPS warning | Install the .NET 10 SDK/runtime. Trust the Development HTTPS certificate with dotnet dev-certs https --trust and use the documented HTTPS profile. |

Detailed architecture and verification records remain in [docs/](docs/) and [ai-usage/](ai-usage/).

## Approved business assumptions

- **BA-001: Monthly progressive income tax.** Taxable income is monthly gross pay, including all allowances, without annualizing. Configurable tax brackets use monthly income thresholds, with each rate applied only to the portion within its bracket. Calculate income tax before subtracting social insurance or other deductions; neither reduces taxable income.
- **BA-002: On-demand payslips.** Calculate payslips using current employee data and current payroll configuration, without persisting historical snapshots. The requested month identifies the payroll period and does not restore historical salaries or configuration values. A payslip is a calculation result, not a finalized payroll record.
- **BA-003: Current employee status determines eligibility.** The backend rejects payslip calculation for a currently Inactive employee for every requested month, using the existing Result Pattern with error code `Employee.Inactive`, mapped to HTTP `409 Conflict`. Soft-deleted or nonexistent employees return HTTP `404 Not Found`; this rule does not depend on frontend checks.
- **BA-004: Payroll periods before hiring.** Reject a payroll month earlier than the employee's hire month using the existing Result Pattern with code `Employee.NotYetHired`, mapped to HTTP `409 Conflict`. Compare calendar year and month, not the exact hire day. The hire month passes this check, subject to the other eligibility rules; this does not define partial-month pay.
- **BA-005: Full monthly amounts without proration.** Use the full monthly base salary and fixed allowances for every eligible payroll month, including the hire month regardless of the hiring day. Do not apply daily proration, working-day calculations, attendance adjustments, or partial-month deductions. BA-003 and BA-004 eligibility rules continue to apply.
- **BA-006: Departments and itemized monthly amounts (revised).** Use four business entities: `Employee`, `Department`, `PayComponentType`, and `EmployeePayComponent`. Employee references `DepartmentId`. Reusable pay component types have a `PayComponentKind` of `Allowance` or `Deduction`; each employee/type association holds a non-negative fixed monthly amount and cannot be duplicated. Departments and types are seeded and read-only. Aggregate by kind and show every item on the payslip; income tax and insurance remain separate calculated deductions.
- **BA-007: Monetary precision and rounding.** Use `decimal` for monetary calculations and validate inputs to a maximum of two decimal places, with consistent database monetary scale of two. Sum unrounded tax-bracket contributions before rounding total tax once, and round calculated social insurance once, using `Math.Round(amount, 2, MidpointRounding.AwayFromZero)`. Derive net pay from the rounded tax/insurance and itemized monetary inputs so displayed payslip amounts reconcile exactly; no separate rounding service is needed.
- **BA-008: Simple configurable social insurance.** Calculate social insurance as base monthly salary multiplied by a configurable rate, rounded under BA-007. Support an optional cap but leave it disabled by default. No insurance-specific entities, management screens, additional services, or complex rules are required.

For the optional cap, the simple specification default is a maximum monthly deduction, applied before rounding when a cap is configured; an absent/null cap leaves the percentage calculation uncapped. This interpretation is a documented implementation assumption under the scope instruction to use simple defaults, not an explicit assessment rule or a separately approved cap interpretation.

## Architecture decision

The payroll calculation engine is independent of persistence. Application orchestration supplies employee inputs and payroll configuration. See [ADR-0001](docs/adr/0001-on-demand-payslip-calculations.md).

Keep salary/allowance inputs separate from the core tax, insurance, and net-pay calculation so future proration can adjust those inputs without rewriting the engine. Do not add proration-specific abstractions or a proration implementation for this future possibility.

The four-entity model supersedes the former five-entity design while retaining itemization; see [ADR-0003](docs/adr/0003-unified-pay-components-and-departments.md). It adds no history, effective dates, percentage-based allowances, or approval workflows. All other approved business assumptions remain unchanged.

Tax brackets, social insurance rate, and the default-disabled optional cap are in `appsettings.json`, bound through `PayrollOptions` and `TaxBracketOptions` using the .NET Options Pattern and startup validation. Composition supplies ordinary rule values to `PayrollCalculator`, which has no EF Core, `IConfiguration`, or `IOptions` dependency. No `IsTaxable`, `TaxScheme`, `PayrollPolicy`, or `TaxBracket` database entities are introduced.

Frontend state uses native Angular Signals, with Angular Services for API communication and RxJS for asynchronous operations where appropriate. Keep state local to components; use a feature-scoped service for shared state only when necessary. Do not introduce NgRx, NgRx Signal Store, or unnecessary state-management abstractions.

## JWT authentication bonus: Development setup

The implementation follows [AUTH-001–AUTH-007](docs/auth-requirements-analysis.md). Employee is the sole login identity. All employee, catalog, and payroll endpoints require a JWT. HR can use all of them; an Employee can read only their own payslip. Public `POST /auth/login` returns `accessToken`, UTC `expiresAt`, `employeeId`, and `role`.

Apply migrations, then launch the https profile. Development settings enable both seeds and provide the public demo passwords automatically. A missing signing key is generated in memory for Development only and is neither logged nor saved. Production loads no demo defaults, rejects authentication seeding and requires an explicitly configured signing key of at least 32 UTF-8 bytes. The JWT issuer, audience and lifetime remain configurable; lifetime defaults to 30 minutes. Existing seed credentials and roles are never overwritten.

The seed uses the existing hasher, creates no extra employees, and preserves credentials and roles on reruns. Existing and newly created employees default to Employee with no credentials. Omar receives HR only when his credentials are first provisioned; Alice remains Employee. There is no registration or credential-management API. Angular keeps tokens only in memory: reload, expiration, or logout requires another login. Logout does not revoke a JWT held elsewhere before expiration. The backend checks current employee status and role on protected requests.

## Known limitations

- Historical reproducibility is outside the approved scope: recalculating the same month after employee data or payroll configuration changes can produce a different result.
- Generated payslips are not stored, finalized payroll records.
- An employee who is Inactive today cannot receive a calculation for an earlier month when they were Active; historical employment status is not restored.
- Partial-month employment always uses full monthly base salary and fixed allowances; attendance-based adjustments and partial-month deductions are excluded.
- The assessment uses illustrative configurable financial rules rather than any country's statutory payroll rules. Routine implementation defaults are recorded in the specification, without extending the approved scope.
- Production deployment, credential management, and token revocation are outside this assessment delivery.
- The template emits an AutoMapper development/testing license warning. No production license is asserted here.

## Analysis and AI usage

- [Domain glossary](GLOSSARY.md)
- [Requirements analysis](docs/requirements-analysis.md)
- [Specification handoff](docs/specification-handoff.md)
- [Implementation specification](docs/implementation-specification.md)
- [Approved redesign and implementation impact](docs/domain-redesign-impact.md)
- [AI-assisted redesign session record](ai-usage/domain-redesign-session.md)
- [AI-assisted analysis session record](ai-usage/requirements-analysis-session.md)
- [AI-assisted specification session record](ai-usage/implementation-specification-session.md)

Code and documentation include AI-authored and AI-assisted work. Per-ticket implementation and merge records in [ai-usage/](ai-usage/) identify prompts, tools, changes, and actual checks; [issue #6](ai-usage/implementation-ticket-6.md) records submission readiness and the [coordinator acceptance record](ai-usage/integrated-acceptance.md) documents the actual API/browser/AXE results. The [independent final review](ai-usage/final-code-review.md) and remediation are complete. These records are not a full chat export. No human handwritten-code authorship is claimed; the submitter must resolve any assessment authorship/export obligation before submission. The confidential assessment PDF is excluded.
