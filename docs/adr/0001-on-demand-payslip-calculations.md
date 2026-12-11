# Calculate payslips on demand without historical snapshots

Approved on 2026-12-10 during requirements analysis (Q2). The assessment requires monthly payslip calculations but does not require payroll history; we will calculate from current employee data and payroll configuration without persisting historical snapshots, treating the requested month as the payroll period rather than a historical lookup. This keeps scope focused at the cost of historical reproducibility: repeated calculations for the same month may change after salary or configuration changes, and results are not finalized payroll records.

Keep the calculation engine independent of persistence and pass its employee inputs and configuration through application orchestration. Future snapshot storage can then supply inputs or retain results without rewriting the calculation engine; snapshots themselves are outside the current scope.
