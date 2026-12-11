# Use departments and unified employee pay components

Status: accepted by the user on 2026-12-10; supersedes [ADR-0002](0002-itemized-employee-payroll-inputs.md) and revises BA-006. Use four business entities: Employee, Department, PayComponentType, and EmployeePayComponent. Employee references DepartmentId; PayComponentType has a PayComponentKind enum of Allowance or Deduction; EmployeePayComponent holds one non-negative fixed monthly amount per employee/type. Departments and component types are seeded and read-only.

This replaces duplicated allowance/deduction structures with one association and makes department membership explicit, while retaining itemized input and payslip display. Classification now comes from the referenced type; validation, aggregation, and display must respect its kind. No historical records, catalog management, or speculative abstractions are introduced.

Tax brackets, insurance rate, and optional cap remain in appsettings.json, bound through PayrollOptions and TaxBracketOptions with the .NET Options Pattern and startup validation. PayrollCalculator receives ordinary calculation inputs, independent of persistence and configuration providers. Do not add IsTaxable, TaxScheme, PayrollPolicy, or TaxBracket database entities. BA-001–BA-005 and BA-007–BA-008 remain unchanged.
