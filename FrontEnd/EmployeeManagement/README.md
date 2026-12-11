# EmployeeManagement Angular client

See [setup and demo](../../docs/setup.md) for SQL/API configuration and [architecture](../../docs/architecture.md) for dependency choices.

From this directory, using verified Node 24.22.2/npm 12.2.3:

```powershell
npm ci
npm start -- --host localhost --port 4200
```

Open http://localhost:4200/employees. The development proxy forwards /api/** to API port 5100. Apply migrations and start the API first. Routes include /employees/new, /employees/:id/edit and /employees/:id/payslip; deletion is available from the list and current detail appears after save. Catalogs are read-only.

```powershell
npm test -- --watch=false
npm run build
```

Vitest/jsdom run through Angular CLI. No ng e2e runner is configured. Browser/AXE results appear in [submission verification](../../docs/submission-verification.md). Production output is under dist/EmployeeManagement; serving it requires an explicit API proxy/deployment configuration. Employee routes render on the client. Monetary fields stay decimal strings; the backend calculates payroll.
