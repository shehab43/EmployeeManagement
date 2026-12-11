# README Getting Started verification

The user requested a complete fresh-clone evaluation guide in README, explicitly authorizing publication of Admin@12345 and Employee@12345 as public Development-only sample passwords. These are supplied by the guide's environment overrides; no credential or authentication code was changed. The generated JWT signing key and SQL authentication credentials remain outside the repository.

Inspected project/package files, lockfile-installed CLI engine requirements, Angular serve/proxy configuration, launch profiles, API startup/options/seeds and existing setup documentation. Added nine Getting Started sections with PowerShell commands, prerequisite versions, exact clone URL, folder map, migration/tool commands, API/Swagger/Angular URLs, automatic opt-in seeding, demo access, walkthrough, test commands and troubleshooting. Preserved existing business assumptions, architecture, auth limitations and AI records. Preserved the user's separate Swagger-label change in Program.cs.

Verification used a new temporary source export of the current working tree, excluding ignored/generated files and the confidential assessment PDF. This tests the current uncommitted implementation rather than falsely claiming those changes are already in the remote clone. No existing node_modules, build output or private configuration was copied. The database EmployeeManagementDemo did not exist before verification; it was created by EF migration, without resetting another database. The exported source directory was under the OS temporary directory, not an evaluator-specific path used in README.

Executed the documented restore and EF tool installation commands (tool version 10.0.7). All four migrations applied and were listed as applied. Started the API at http://localhost:5100 in Development with the exact documented environment settings and public demo passwords. Sample seeding created three employees and three departments; four component types came from migrations. Confirmed Omar authenticated as HR, Alice as Employee, Alice's own payslip returned200, and her employee-list request returned403. Swagger UI and its OpenAPI JSON both returned200.

Executed npm ci from the fresh frontend copy (380 packages added; audit reported zero vulnerabilities), then the documented npm start command. Confirmed http://localhost:4200/login returned200 and the checked-in proxy forwarded login, catalog and employee requests. Through the proxy, created a synthetic employee with the walkthrough's salary/components, calculated net10100.00, then deleted that synthetic record with204. The walkthrough UI actions and pagination controls were checked against the actual templates; no fresh browser automation or accessibility audit was performed in this session.

Because this machine has an existing User Secrets file, restarted the API with an isolated APPDATA directory plus the documented process environment. Both demo accounts still authenticated and repeated seeding retained three visible employees. SQL verification confirmed four applied migrations and exactly one credentialed HR plus one credentialed Employee. The demo database remains available; its test employee is soft-deleted. No database was dropped or reset.

Executed the documented test/build commands from the temporary source copy:

- dotnet test BackEnd/Unit.Tests/Unit.Tests.csproj:132/132 passed.
- dotnet run --project BackEnd/Application.Tests:67/67 passed.
- npm test -- --watch=false:50/50 passed.
- npm run build:passed.

Observed existing AutoMapper Development license, EF role-default/sentinel, HTTP HTTPS-redirect and npm blocked-install-script warnings. They did not prevent this setup or its checks; no unrelated implementation/dependency changes were made. The build environment was SDK11.0.101 with .NET/ASP.NET10.0.16 runtimes, Node24.22.2 and npm12.2.3. Angular CLI's installed Node range includes24.15.0 or later within24.x. The README distinguishes the net10.0 requirement from the newer SDK used for verification.

AI assistance used execution tools for PowerShell/rg inspection, documentation editing, isolated source export, dotnet/npm commands, local HTTP verification and SQLCMD schema/row-count checks. No new skill, plugin, service, Docker configuration or CI workflow was introduced. Nothing was committed or pushed; existing unrelated working-tree changes were preserved.
