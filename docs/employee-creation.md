# Employee creation and current detail (issue #2)

Issue #2 extends department-based browsing with atomic employee creation, current detail, read-only catalogs, and the lazy client-rendered `/employees/new` route. Use the [existing setup](employee-browsing.md#run-locally); its `/api/**` development proxy also forwards catalog and detail calls. No update, delete, catalog-management, or payslip feature is included.

## API

- `GET /departments`: available `{id, name}` entries.
- `GET /pay-component-types`: available fixed `{id, name, kind}` entries, with kind `Allowance` or `Deduction`. Catalogs expose no write endpoints.
- `POST /employees`: returns `201`, a detail response, and its `Location`.
- `GET /employees/{id}`: returns current detail, or `404` for unavailable employees.

Example body (replace IDs with catalog values):

```json
{
  "fullName": "Alex Morgan",
  "email": "alex@example.test",
  "jobTitle": "Engineer",
  "departmentId": "20000000-0000-0000-0000-000000000001",
  "hireDate": "2020-01-15",
  "baseMonthlySalary": "10000.00",
  "status": "Active",
  "payComponents": [
    { "payComponentTypeId": "40000000-0000-0000-0000-000000000001", "amount": "0.00" },
    { "payComponentTypeId": "40000000-0000-0000-0000-000000000003", "amount": "100.00" }
  ]
}
```

Detail includes the employee fields, `id`, `departmentName`, and one `payComponents` collection adding `payComponentTypeName` and catalog-owned `kind`. Monetary responses are invariant JSON strings with exactly two fractional digits. Writes accept decimal strings with at most two fractional digits and values within decimal(18,2); salary must be positive, component amounts non-negative. Numeric JSON money, exponent notation, separators, and excess precision are rejected without rounding. Domain/Application values remain decimal; Angular retains textual amounts without Number conversion.

Full name and job title are required, trimmed, and limited to 100 characters; email is required, trimmed, valid, and limited to 256. Hire date is required `yyyy-MM-dd`, no later than UTC today; status is exactly `Active` or `Inactive`. Department/type IDs must reference available catalog entries. Components are required as an array; `[]` and zero amounts are valid. A type may appear once per employee and may be shared across employees. Income tax and social insurance are calculated separately and cannot be assigned fixed amounts.

Validation uses the existing `application/problem+json` format with fields such as `departmentId`, `baseMonthlySalary`, and `payComponents[0].amount`. Duplicate email returns `409`/`Employee.EmailNotUnique` on `email`; an unfiltered case-insensitive unique index reserves deleted addresses too. Recognized concurrent component conflicts return `Employee.ItemDuplicate` on `payComponents`. Existing command transaction handling saves employee and components together and rolls back failures. Detail/catalog queries are read-only.

The Signal Forms screen groups editors by kind, submits one collection, rejects duplicate types, preserves values on API errors, associates field messages, focuses the heading after submission, prevents double submission, and displays saved catalog detail. Returning to the list reloads it.

## Schema and verification

`InitialEmployeeBrowse` and `EmployeeDepartments` remain unchanged. Forward migration `20261210181601_EmployeePayComponents` adds the shared catalog and assignments, restricted FKs, non-negative amount and valid-kind/calculated-name checks, a filtered active employee/type unique index, and salary/status checks. It seeds Transport, Housing, Loan repayment, and Other deduction using stable IDs `40000000-0000-0000-0000-000000000001` through `...0004`. Startup employee seeding leaves this migration-seeded component catalog unchanged, including retained/deleted values and audits. Never rewrite applied migrations or reset the existing acceptance database.

Continuation checks on 2026-12-10 passed: backend solution build (zero warnings/errors), xUnit 30/30, executable regressions 50/50, retained Angular 10/10, production Angular build, EF no pending model changes/migrations, and SQL Server component constraint/seed/rollback probe. The acceptance database retains three original employees, four component types, and zero assignments after fixture rollback. See the [AI record](../ai-usage/implementation-ticket-2.md) for exact commands, attributed historical TDD, and file manifest.

Historical jsdom AXE evidence reports zero violations/16 passes with color contrast incomplete; this is not rendered-browser contrast acceptance. Full integrated API script and browser acceptance remain coordinator work after all features. No full-system acceptance is claimed here.
