SET NOCOUNT ON;
SET XACT_ABORT OFF;
IF DB_NAME() <> N'EmployeePayroll_Acceptance_20261210_1a2604f'
    THROW 51000, 'Unexpected acceptance database.', 1;
BEGIN TRANSACTION;
BEGIN TRY
    UPDATE TOP (1) Employees SET DepartmentId='90000000-0000-0000-0000-000000000009';
    THROW 51000, 'Missing department FK accepted.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() <> 547 THROW;
END CATCH;
BEGIN TRY
    UPDATE TOP (1) Employees SET DepartmentId=NULL;
    THROW 51000, 'Null department accepted.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() <> 515 THROW;
END CATCH;
BEGIN TRY
    DELETE FROM Departments WHERE Id='20000000-0000-0000-0000-000000000001';
    THROW 51000, 'Department deletion cascaded or was accepted.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() <> 547 THROW;
END CATCH;
BEGIN TRY
    INSERT Departments (Id, Name, CreatedOn, CreatedById, IsDeleted)
    VALUES ('90000000-0000-0000-0000-000000000009', N'engineering', SYSUTCDATETIME(), N'', 0);
    THROW 51000, 'Case-equivalent department name accepted.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() NOT IN (2601,2627) THROW;
END CATCH;
IF (SELECT COUNT(*) FROM Employees) <> 3 OR (SELECT COUNT(*) FROM Departments) <> 3
    THROW 51000, 'Constraint probes changed the retained row counts.', 1;
ROLLBACK TRANSACTION;
PRINT 'PASS SQL Server: required FK, rejected missing/null membership, restricted catalog deletion, case-insensitive unique department name';
