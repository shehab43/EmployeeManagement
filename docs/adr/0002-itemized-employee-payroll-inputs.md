# Use itemized employee allowances and deductions

Status: superseded by [ADR-0003](0003-unified-pay-components-and-departments.md) on 2026-12-10. The original decision below is retained as history; itemization remains required, but the five-entity schema is no longer the approved model.

Approved on 2026-12-10. The assessment leaves payroll input modeling open; the user chose Employee, AllowanceType, EmployeeAllowance, DeductionType, and EmployeeDeduction instead of two aggregate Employee totals so types can be reused while employee amounts and payslip items remain distinct. This adds schema and validation work in exchange for itemized input and display; totals are derived by the calculator, and income tax/social insurance remain separate calculated deductions rather than stored employee deduction items.

Keep this model limited to current fixed monthly amounts, non-negative values, and one item per type per employee. No history, effective dates, percentage-based allowances, approval workflows, or speculative abstractions are included.
