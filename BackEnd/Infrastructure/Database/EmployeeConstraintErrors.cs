using Domain.Common;
using Domain.Entities.Employees;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Database;

public static class EmployeeConstraintErrors
{
    public static Error? From(Exception exception)
    {
        if (exception is not DbUpdateException { InnerException: SqlException sql } || sql.Number is not (2601 or 2627))
            return null;
        if (sql.Message.Contains("'IX_Employees_Email'", StringComparison.Ordinal)) return EmployeeErrors.EmailNotUnique;
        if (sql.Message.Contains("'IX_EmployeeAllowances_EmployeeId_AllowanceTypeId'", StringComparison.Ordinal)
            || sql.Message.Contains("'IX_EmployeeDeductions_EmployeeId_DeductionTypeId'", StringComparison.Ordinal))
            return EmployeeErrors.ItemDuplicate;
        return null;
    }
}
