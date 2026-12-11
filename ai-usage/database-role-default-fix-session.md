# Database target and Employee role default fixes

The user reported SQL Server2714 (Users already exists) during Update-Database and EF warning20601 for Employee.Role. The diagnosing-bugs skill guided reproduction and real-provider regression checks. Read the actual configuration, context factory, complete migration chain, schema/history, auth seeds, glossary and ADR-0003. Preserved preceding uncommitted refactoring/docs and the separate user Swagger-label edit.

## Root causes and reproductions

The design-time factory had been commented out locally, so EF used API hosting configuration. Base appsettings targeted shehab, Development appsettings overrode it with takwene; the old active factory would instead have defaulted to EmployeeManagement. The inspected process had no connection/environment overrides. Inspected User Secrets without printing secrets and found no connection override there. The actual local takwene database contained Artists, Dsps, Tracks, TrackDistributions and Users, plus migration IDs20260717143151_DataBaseSeeder and20261209162131_intiallCreate, belonging to another project. It had no EmployeeManagement migration IDs. The project's InitialEmployeeBrowse correctly creates Users as part of its original schema; EmployeeAuthentication later drops it. Those migrations cannot be applied over the unrelated Takwene schema. A transactional CREATE Users probe reproduced2714 and rolled back. No tables or history entries were deleted or manually marked applied.

EmployeeRole remains HR=0 and Employee=1. The SQL default is Employee, but the unconfigured EF sentinel was CLR0, causing an explicitly provisioned HR before insert to be omitted and replaced with Employee. Added a real SQLite insert/reload regression before the fix; the suite failed67/68 with "Database default overwrote explicitly assigned HR or Employee default." This confirms a persisted-value defect, not merely cosmetic logging.

## Changes

- EmployeeConfiguration now uses HasDefaultValue(EmployeeRole.Employee).HasSentinel(EmployeeRole.Employee), retaining the enum values, database default and role semantics. No database schema change is required; EF reports no pending model changes.
- appsettings.json uses the dedicated localhost/EmployeeManagementDemo Windows-authenticated connection. Removed the Development takwene override so both environments resolve the same configured target unless explicitly overridden.
- Removed the already-commented ApplicationDbContextFactory rather than restoring a separate hard-coded fallback. Standard API configuration now supplies runtime and design-time connections consistently.
- The locally generated IntiallCreate migration had empty Up/Down methods and was unapplied. Removed it with EF's migrations remove command, which restored the previous snapshot; the original four migrations were preserved unchanged. No history was manually edited.
- Added insert/reload coverage for ordinary Employee/null credentials and explicitly provisioned HR. Its SQLite and opt-in SQL Server versions promote warning20601 to an exception. Added the guarded --sql-auth-acceptance runner; SQL fixtures roll back.
- README now explains effective target inspection, explicit Visual Studio PMC project/connection arguments, environment precedence, and recovery by choosing a dedicated database rather than faking history or deleting individual tables. PMC commands were checked against their CLI equivalents; Visual Studio itself was not automated.

## Actual verification

Created a fresh EmployeeManagementDemo database using the README configuration. Applied InitialEmployeeBrowse, EmployeeDepartments, EmployeePayComponents and EmployeeAuthentication. Verified the resulting tables: Departments, Employees, EmployeePayComponents, PayComponentTypes and __EFMigrationsHistory; no Users table. History contains exactly the four project migration IDs. Repeated database update was a no-op. EF dbcontext info resolved localhost/EmployeeManagementDemo even with no connection override or saved User Secrets. EF has-pending-model-changes succeeded.

Backend build passed (0 warnings/errors on this run); unit suite132/132 passed; executable SQLite/HTTP/auth/persistence suite68/68 passed. The SQL Server role-insert regression passed with warning20601 configured to throw, and fixtures rolled back. The SQL default remained N'Employee'.

Started the actual API in Development with isolated APPDATA and the README's public demo passwords, no connection override, and a generated signing key kept out of output/source. Startup seeded three employees, with one credentialed HR and one credentialed Employee; the third remains uncredentialed. Both POST /auth/login calls succeeded with expected roles. HR employee listing returned three records, Alice's own payslip returned200, and her employee-list request returned403. Warning20601 did not occur at startup; only the existing AutoMapper Development license warning was observed before the HTTP probes. No existing database was reset; the unrelated Takwene schema/history was preserved.

Tools used: PowerShell, rg, apply_patch, dotnet build/test/run, EF CLI10.0.7, SQLCMD, and local HTTP requests through the execution tool. No credential/token/hash values were emitted. The two public demonstration passwords remain explicitly authorized documentation examples. No commits, pushes or merges were performed.
