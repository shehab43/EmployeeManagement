# JWT authentication and authorization bonus: requirements analysis

Status: AUTH-001–AUTH-007 approved. This bonus is separate from the approved mandatory employee and payroll scope. These requirements are the source of truth for implementation.

**Development bootstrap revision approved on 2026-12-12:** The user superseded AUTH-003's environment-only credential provisioning and explicit seed opt-in. `appsettings.Development.json` now contains the public demonstration passwords Admin@12345 (Omar/HR) and Employee@12345 (Alice/Employee), with both seeds enabled by default. Emails remain in EmployeeSeed. Passwords are hashed and existing credentials/roles are preserved. Development generates an in-memory signing key per API process when none is configured; configured keys are preserved. Production loads no demo defaults, rejects authentication seeding and requires an explicitly configured signing key. The earlier provisioning wording below records the original decision; this revision governs Development setup. Other authentication, authorization and payroll decisions are unchanged.

## AUTH-001 — Employee is the authentication identity

**Approved by the user, 2026-12-11.** Employee is the sole authentication identity; there is no separate User identity or Employee–User relationship. The existing Employee email is the login identifier, and Employee.Id is the JWT subject. Employees without configured credentials cannot log in. The access roles are HR and Employee: HR manages employees and views all payslips; Employee views only their own payslip. Backend authorization must enforce ownership and deny access to inactive or soft-deleted employees. Password hashes never appear in employee API responses, and ordinary employee writes cannot modify roles or credentials.

The project has no real or production User data to preserve. Do not migrate User rows or add compatibility code. Remove the User entity, repository contract/implementation, EF configuration and obsolete dependencies; remove the Users table with a new forward EF Core migration. Preserve the existing Employee and payroll data, mandatory functionality, and BA-001–BA-008. Reuse the existing JWT provider, password hasher, bearer middleware and claim-based auditing wherever applicable. Do not rewrite applied migrations or reset the database.

**Initial-code impact identified during analysis:** User was mapped in ApplicationDbContext and existing migrations; IUserRepository/UserRepository and UserConfiguration supported it. Generic persistence/audit regression tests used User as a fixture. Audit fields obtain the current actor from the JWT name-identifier claim rather than loading User, so they can continue to record Employee.Id. Employee create/update DTOs contain no auth fields; keep those separate from credential and role management. JWTs are stateless, so backend access checks must use current Employee status and soft-deletion state for protected requests if access is to end immediately.

AUTH-001 alone did not define registration, credential provisioning, refresh tokens or frontend storage. The subsequent approved decisions below settle the in-scope choices.

## AUTH-002 — Short-lived access session without refresh tokens

**Approved by the user, 2026-12-11.** Issue JWT access tokens with a configurable lifetime, defaulting to 30 minutes. Keep the signing key and token settings configurable and outside committed secrets. Angular holds the access token only in memory using native Signals; neither localStorage nor sessionStorage is used. There is no refresh token, token persistence, or refresh workflow in this scope. Expiration or a page reload requires a new login. Logout clears the in-memory token and authentication state.

Protected backend requests must check the current Employee record, including active status, soft-deletion state and role. Reject access when the employee is inactive, deleted or the token carries outdated authorization privileges. The JWT signature and expiration checks remain mandatory; current-record checks supplement them.

**Intentional assessment-scope trade-off:** Memory-only storage reduces exposure to persistent browser storage and keeps the implementation small, at the cost of losing the session on reload. Logout removes the browser's token but does not revoke an already issued JWT held elsewhere; that token can remain usable until its configurable expiration unless the employee is disabled/deleted or their authorization changes. No token blacklist or revocation store is introduced.

## AUTH-003 — Development credential bootstrap

**Approved by the user, 2026-12-11.** Reuse the existing active sample employees Omar as HR and Alice as Employee. Do not create extra employee records for authentication. Supply their development passwords through environment variables or .NET User Secrets and hash them using the existing password hashing service. Run authentication seeding only in Development and only when explicitly enabled; it must be idempotent, must not overwrite credentials or silently change roles, and must fail clearly when enabled without all required credentials. Never hard-code, log, or commit passwords.

Other employees cannot log in until credentials are explicitly provisioned. The current bonus excludes registration, password recovery and credential-management APIs. Configuration and development setup requirements are summarized in the README. Exact setting names are an implementation detail to settle when the configuration contract is designed; this document contains no real secret values.

## AUTH-004 — Public email/password login

**Approved by the user, 2026-12-11.** `POST /auth/login` accepts email and password without an existing token. A successful response contains `accessToken`, `expiresAt` in UTC, `employeeId`, and `role`. Use `LoginCommand`, `LoginCommandValidator`, `LoginCommandHandler`, the existing sequential `ValidationBehavior`, `IEmployeeRepository`, the existing password hasher and JWT provider. FluentValidation rejects missing or malformed request fields with HTTP 400. Credential verification and account eligibility stay in the handler or existing authentication service, outside the request validator.

Unknown email, incorrect password, absent stored credentials, inactive Employee and soft-deleted Employee all return the same `Auth.InvalidCredentials` error and HTTP 401 through the existing Result/Problem Details path. Do not disclose account existence or eligibility in messages or introduce obvious authentication timing differences; use equivalent password-hashing work for absent accounts where practical. Never log passwords, password hashes or access tokens. Protected backend endpoints must enforce current employee status, role and resource ownership; login response fields or Angular guards are not authorization evidence.

## AUTH-005 — Central authorization and current identity

**Approved by the user, 2026-12-11.** Missing, invalid or expired JWTs return HTTP 401. A token whose Employee no longer exists, is inactive, is soft-deleted, or now has a different role from its claim also returns HTTP 401. A valid, current Employee lacking the required role or resource ownership receives HTTP 403. HR may access all employee management, catalog and payroll endpoints. The Employee role may access only that Employee's own payslip. Reject an unauthorized EmployeeId mismatch before loading the requested employee or payroll data.

Derive the actor's EmployeeId from the validated JWT identity, never client-supplied identity data. Enforce authentication and authorization centrally through the existing ASP.NET Core infrastructure, using `IEmployeeRepository` to check the current identity. Reuse the current-identity result within a request so authentication and authorization do not repeat the same database lookup. Do not add a custom permission framework. Preserve existing Problem Details mapping and payroll business errors once a request is authorized. Angular guards and hidden actions are supplementary UI behavior, not a security boundary.

## AUTH-006 — Angular authentication state and navigation

**Approved by the user, 2026-12-11.** Use a small Angular AuthService with native Signals and computed Signals. Hold authentication state and the access token only in memory. After login, send HR to the employee list and Employee to their own payslip. Use functional authentication/authorization guards; limit Employee routes to that employee's own payslip and hide unauthorized navigation and actions. Guards must reject expired in-memory sessions.

Use a functional HTTP interceptor that attaches the JWT only to the configured backend API. A protected endpoint's HTTP 401 clears auth state and redirects to login; HTTP 401 from login is instead shown as invalid credentials. HTTP 403 preserves the session and displays access denied. Expiration, logout and reload follow AUTH-002. Preserve existing form validation and business error presentation. Frontend guards and visibility supplement, but never replace, backend authorization. Do not add NgRx, browser token persistence, refresh tokens or another state-management abstraction.

## AUTH-007 — Default role and absent credentials

**Approved by the user, 2026-12-11.** Give all existing and newly created Employees the Employee role and a null `PasswordHash` through the forward migration and Employee creation workflow. An Active Employee without credentials cannot log in. Ordinary employee create/update requests neither accept nor modify role or credentials. When the explicitly enabled Development auth seed first provisions Omar's credentials, assign HR; provision Alice with Employee. Keep seeding idempotent, never overwrite credentials or silently change roles, and report conflicting existing seed state clearly. Add no account-status property, credential-management API or supporting abstraction beyond the approved scope.

## Focused acceptance and security scenarios for specification

- Login succeeds for an active credentialed Omar/Alice with the approved role, identity and UTC expiration response. Missing/malformed input returns400; unknown email, wrong password, no hash, inactive or soft-deleted Employee returns identical `Auth.InvalidCredentials`/401, with no obvious timing distinction or sensitive logging.
- A missing/invalid/expired token and a token for a now-inactive, soft-deleted or role-changed Employee return401. A current Employee with insufficient role or wrong payslip owner returns403 before the requested employee is loaded. HR can access employee management, catalogs and all payslips; Employee can access only their own payslip. Authorized payroll eligibility and calculation responses retain BA-001–BA-008 behavior.
- Development auth seeding runs only when explicitly enabled; missing secrets or conflicting existing credentials/roles fail clearly. A second run does not change hashes or roles. Existing/new Employees without credentials remain unable to log in. No password hash appears in employee API responses or logs.
- Angular login redirects by role; guards reject missing/expired sessions and unauthorized routes. The interceptor sends the token only to the configured API; protected401 clears state and navigates to login, login401 shows invalid credentials, and403 keeps the session with an access-denied message. Reload and logout clear memory-only state; no browser token persistence or refresh flow exists.
- The forward migration removes the obsolete Users table and adds Employee auth columns/defaults without disturbing employee/payroll records. Adapt generic repository and audit regressions that currently use User as a fixture; preserve their behavioral assertions.

## Implementation handoff

AUTH-001–AUTH-007 resolve the essential identity, role, login, token, seeding, backend authorization and Angular behavior decisions. The user approved direct TDD implementation without a separate specification or ticket phase. Authentication remains an optional bonus; mandatory employee/payroll behavior and the approved four-business-entity model remain in scope and unchanged.
