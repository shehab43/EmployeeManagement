-- Run only against the named acceptance database at InitialEmployeeBrowse.
-- SQLCMD variable MigrationScript points to EF's generated forward script.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME() <> N'EmployeePayroll_Acceptance_20261210_1a2604f'
    THROW 51000, 'Unexpected acceptance database.', 1;
IF COL_LENGTH('Employees', 'Department') IS NULL
    THROW 51000, 'Upgrade regression requires the original schema.', 1;
BEGIN TRANSACTION;
-- Fixtures are rolled back with the schema change. Include a custom name,
-- a case-equivalent deleted employee, and an empty retained legacy name.
INSERT Employees (Id, FullName, Email, JobTitle, Department, HireDate, BaseMonthlySalary,
    Status, CreatedOn, CreatedById, UpdatedOn, UpdatedById, DeletedBy, DeletedAt, IsDeleted)
VALUES
('90000000-0000-0000-0000-000000000001', N'Upgrade fixture', N'upgrade1@example.test', N'Tester', N'Research & Delivery', '2020-01-01', 123.45,
    N'Active', '2020-01-01', N'creator', '2021-01-01', N'editor', NULL, NULL, 0),
('90000000-0000-0000-0000-000000000002', N'Deleted fixture', N'upgrade2@example.test', N'Tester', N'research & delivery', '2020-01-01', 9999999999999999.99,
    N'Inactive', '2020-01-01', N'creator', '2021-01-01', N'editor', '90000000-0000-0000-0000-000000000009', '2022-01-01', 1),
('90000000-0000-0000-0000-000000000003', N'Legacy fixture', N'upgrade3@example.test', N'Tester', N'', '2020-01-01', 1.00,
    N'Active', '2020-01-01', N'creator', NULL, NULL, NULL, NULL, 0);
SELECT * INTO #Before FROM Employees;
GO
:r "$(MigrationScript)"
GO
IF (SELECT COUNT(*) FROM Employees) <> (SELECT COUNT(*) FROM #Before)
    THROW 51000, 'Employee count changed during upgrade.', 1;
IF EXISTS (
    SELECT Id, FullName, Email, JobTitle, HireDate, BaseMonthlySalary, Status,
        CreatedOn, CreatedById, UpdatedOn, UpdatedById, DeletedBy, DeletedAt, IsDeleted FROM #Before
    EXCEPT
    SELECT Id, FullName, Email, JobTitle, HireDate, BaseMonthlySalary, Status,
        CreatedOn, CreatedById, UpdatedOn, UpdatedById, DeletedBy, DeletedAt, IsDeleted FROM Employees)
    THROW 51000, 'Employee values or audits changed during upgrade.', 1;
IF EXISTS (SELECT 1 FROM #Before b JOIN Employees e ON e.Id=b.Id
    LEFT JOIN Departments d ON d.Id=e.DepartmentId
    WHERE d.Id IS NULL OR d.Name COLLATE Latin1_General_100_CI_AS <> b.Department COLLATE Latin1_General_100_CI_AS)
    THROW 51000, 'Department meaning was lost during backfill.', 1;
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('Employees') AND name='DepartmentId' AND is_nullable=1)
    THROW 51000, 'DepartmentId must be required.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name='FK_Employees_Departments_DepartmentId' AND delete_referential_action=0 AND is_not_trusted=0)
    THROW 51000, 'Required trusted non-cascading FK missing.', 1;
PRINT 'PASS forward upgrade preserves employees, custom/case-equivalent/empty departments, soft deletion, money and audits';
ROLLBACK TRANSACTION;
GO
