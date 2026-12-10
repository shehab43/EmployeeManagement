# Employee Management and Payroll Calculation

The application manages employee records and calculates monthly payslips.

## Language

**Employee**:
A person whose employment details and base monthly salary are maintained for payroll calculation.
_Avoid_: User, account (these describe access identities, not employee records).

**Base monthly salary**:
An employee's full salary for an eligible month before allowances or deductions, required to be greater than zero and unchanged by the day of hire.
_Avoid_: Gross salary, net salary.

**Allowance**:
A fixed monetary amount added in full to base monthly salary for an eligible month, such as transport or housing allowance, without adjustment for the day of hire.

**Allowance type**:
A reusable category of allowance, such as transport or housing, shared across employees without prescribing a shared amount.

**Employee allowance**:
An employee's fixed, non-negative monthly amount for an allowance type; the same type may appear only once for that employee.

**Salary proration**:
An adjustment of monthly pay to reflect employment for only part of a month; it is excluded from this application's approved payroll scope.

**Gross pay**:
Base monthly salary plus allowances.
_Avoid_: Base salary, net pay.

**Income tax**:
A payroll deduction calculated progressively on monthly gross pay, including all allowances, before subtracting social insurance or other deductions.

**Taxable monthly income**:
The employee's monthly gross pay used to calculate income tax, without annualizing or subtracting deductions.
_Avoid_: Annual taxable income, net pay.

**Progressive tax bracket**:
A monthly income range with a configurable tax rate applied only to the portion of taxable monthly income within that range.

**Social insurance**:
A payroll deduction calculated as a configurable percentage of base monthly salary; optional cap support is available but disabled by default.

**Other deductions**:
The total of an employee's fixed monthly deduction items, subtracted from gross pay in addition to separately calculated income tax and social insurance.

**Deduction type**:
A reusable category for an employee's fixed monthly deduction, excluding income tax and social insurance.

**Employee deduction**:
An employee's fixed, non-negative monthly amount for a deduction type; the same type may appear only once for that employee.

**Net pay**:
Gross pay minus income tax, social insurance, and other deductions.
_Avoid_: Gross pay, base salary.

**Payslip rounding**:
Income tax and social insurance are each rounded once to two decimal places, with exact midpoints rounded away from zero; income tax is rounded after adding all unrounded bracket contributions. Net pay uses these rounded deductions and the itemized amounts, so the displayed components reconcile exactly.

**Payslip**:
An on-demand calculation result for a payroll period using current employee details and payroll rules, showing each allowance and employee deduction individually alongside calculated income tax and social insurance.
_Avoid_: Finalized payroll record, historical payroll snapshot.

**Payroll period**:
The requested calendar month identifying a payslip calculation; it does not imply the use of historical salaries or payroll rules.

**Hire date**:
The employee's employment start date, which must not be in the future.

**Hire month**:
The calendar year and month containing the employee's hire date, and the earliest payroll period that passes the hiring eligibility check regardless of the day of hire.

**Employee status**:
The employee's current Active or Inactive classification; Inactive employees are ineligible for payslip calculation regardless of the payroll period.

**Inactive employee**:
An employee whose current status is Inactive, including when the requested payroll period falls within a time when the employee was Active.

**Deleted employee**:
An employee removed from the available employee records, treated as absent for payslip calculation rather than as an Inactive employee.
_Avoid_: Inactive employee.
